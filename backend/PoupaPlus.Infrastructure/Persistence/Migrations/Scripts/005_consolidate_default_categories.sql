CREATE TABLE default_category_templates (
    code text PRIMARY KEY,
    name text NOT NULL,
    color text NOT NULL,
    sort_order integer NOT NULL UNIQUE CHECK (sort_order > 0),
    is_active boolean NOT NULL DEFAULT true
);

INSERT INTO default_category_templates (code, name, color, sort_order)
VALUES
    ('housing', 'Moradia', '#176b5b', 1),
    ('food', 'Alimentação', '#f97316', 2),
    ('transport', 'Transporte', '#2563eb', 3),
    ('health', 'Saúde', '#dc2626', 4),
    ('leisure', 'Lazer', '#7c3aed', 5),
    ('education', 'Educação', '#0891b2', 6),
    ('subscriptions', 'Assinaturas', '#9333ea', 7),
    ('household_bills', 'Contas da casa', '#0f766e', 8),
    ('shopping', 'Compras', '#be123c', 9),
    ('work', 'Trabalho', '#475569', 10),
    ('family', 'Família', '#db2777', 11),
    ('travel', 'Viagem', '#0284c7', 12),
    ('taxes', 'Impostos', '#ca8a04', 13),
    ('investments', 'Investimentos', '#16a34a', 14),
    ('emergency_fund', 'Reserva de emergência', '#65a30d', 15),
    ('salary', 'Salário', '#22c55e', 16),
    ('freelance', 'Freelance', '#14b8a6', 17),
    ('cashback', 'Cashback', '#84cc16', 18),
    ('reimbursements', 'Reembolsos', '#06b6d4', 19),
    ('review_later', 'Revisar depois', '#9ca3af', 20);

ALTER TABLE categories
    ADD COLUMN template_code text NULL
    REFERENCES default_category_templates(code) ON DELETE RESTRICT;

CREATE TEMPORARY TABLE category_default_matches ON COMMIT DROP AS
WITH aliases(alias_name, template_code) AS (
    VALUES
        ('casa', 'housing'),
        ('moradia', 'housing'),
        ('alimentação', 'food'),
        ('transporte', 'transport'),
        ('saúde', 'health'),
        ('lazer', 'leisure'),
        ('educação', 'education'),
        ('assinaturas', 'subscriptions'),
        ('contas da casa', 'household_bills'),
        ('compras', 'shopping'),
        ('trabalho', 'work'),
        ('família', 'family'),
        ('viagem', 'travel'),
        ('impostos', 'taxes'),
        ('investimentos', 'investments'),
        ('reserva de emergência', 'emergency_fund'),
        ('salário', 'salary'),
        ('freelance', 'freelance'),
        ('cashback', 'cashback'),
        ('reembolsos', 'reimbursements'),
        ('revisar depois', 'review_later')
), ranked AS (
    SELECT
        category_info.id,
        category_info.user_id,
        aliases.template_code,
        row_number() OVER (
            PARTITION BY category_info.user_id, aliases.template_code
            ORDER BY
                (lower(btrim(category_info.name)) = lower(template_info.name)) DESC,
                category_info.id) AS position
    FROM categories category_info
    INNER JOIN aliases ON aliases.alias_name = lower(btrim(category_info.name))
    INNER JOIN default_category_templates template_info ON template_info.code = aliases.template_code
    WHERE category_info.household_id IS NULL
)
SELECT
    ranked.id,
    ranked.user_id,
    ranked.template_code,
    ranked.position,
    first_value(ranked.id) OVER (
        PARTITION BY ranked.user_id, ranked.template_code
        ORDER BY ranked.position) AS survivor_id
FROM ranked;

UPDATE transactions transaction_info
SET category_id = matches.survivor_id
FROM category_default_matches matches
WHERE matches.position > 1
  AND transaction_info.user_id = matches.user_id
  AND transaction_info.category_id = matches.id;

UPDATE budgets budget_info
SET category_id = matches.survivor_id
FROM category_default_matches matches
WHERE matches.position > 1
  AND budget_info.user_id = matches.user_id
  AND budget_info.category_id = matches.id;

UPDATE sync_queue queue_info
SET entity_id = matches.survivor_id
FROM category_default_matches matches
WHERE matches.position > 1
  AND queue_info.user_id = matches.user_id
  AND queue_info.entity = 'category'
  AND queue_info.entity_id = matches.id;

UPDATE sync_changes change_info
SET entity_id = matches.survivor_id
FROM category_default_matches matches
WHERE matches.position > 1
  AND change_info.user_id = matches.user_id
  AND change_info.entity = 'category'
  AND change_info.entity_id = matches.id;

DELETE FROM categories category_info
USING category_default_matches matches
WHERE matches.position > 1
  AND category_info.id = matches.id
  AND category_info.user_id = matches.user_id;

UPDATE categories category_info
SET name = template_info.name,
    color = template_info.color,
    template_code = template_info.code
FROM category_default_matches matches
INNER JOIN default_category_templates template_info ON template_info.code = matches.template_code
WHERE matches.position = 1
  AND category_info.id = matches.id
  AND category_info.user_id = matches.user_id;

INSERT INTO categories (id, user_id, name, color, template_code)
SELECT gen_random_uuid(), user_info.id, template_info.name, template_info.color, template_info.code
FROM users user_info
CROSS JOIN default_category_templates template_info
WHERE template_info.is_active
  AND NOT EXISTS (
      SELECT 1
      FROM categories category_info
      WHERE category_info.user_id = user_info.id
        AND category_info.template_code = template_info.code);

CREATE UNIQUE INDEX ux_categories_user_template
    ON categories (user_id, template_code)
    WHERE template_code IS NOT NULL;
CREATE INDEX idx_default_category_templates_active_order
    ON default_category_templates (is_active, sort_order);

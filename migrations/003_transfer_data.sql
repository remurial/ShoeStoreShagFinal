CREATE TEMP TABLE raw_items AS
SELECT r.order_id, i.*
FROM raw_orders r
CROSS JOIN LATERAL unnest(
    string_to_array(r.products,   '; '),
    string_to_array(r.articles,   '; '),
    string_to_array(r.brands,     '; '),
    string_to_array(r.categories, '; '),
    string_to_array(r.sizes,      '; '),
    string_to_array(r.colors,     '; '),
    string_to_array(r.prices,     '; '),
    string_to_array(r.quantities, '; ')
) AS i(product, article, brand, category, size, color, price, quantity);

INSERT INTO customers (full_name)    SELECT DISTINCT customer       FROM raw_orders;
INSERT INTO employees (full_name)    SELECT DISTINCT seller         FROM raw_orders;
INSERT INTO payment_methods (name)   SELECT DISTINCT payment_method FROM raw_orders;
INSERT INTO order_statuses (name)    SELECT DISTINCT status         FROM raw_orders;
INSERT INTO brands (name)            SELECT DISTINCT brand          FROM raw_items;
INSERT INTO categories (name)        SELECT DISTINCT category       FROM raw_items;
INSERT INTO colors (name)            SELECT DISTINCT color          FROM raw_items;

INSERT INTO customer_phones (customer_id, phone)
SELECT DISTINCT c.id, p.phone
FROM raw_orders r
JOIN customers c ON c.full_name = r.customer
CROSS JOIN LATERAL unnest(string_to_array(r.customer_phones, '; ')) AS p(phone);

INSERT INTO addresses (customer_id, address)
SELECT DISTINCT c.id, r.delivery_address
FROM raw_orders r
JOIN customers c ON c.full_name = r.customer;

INSERT INTO products (article, name, brand_id, category_id, price)
SELECT DISTINCT i.article, i.product, b.id, c.id, i.price::NUMERIC
FROM raw_items i
JOIN brands b     ON b.name = i.brand
JOIN categories c ON c.name = i.category;

INSERT INTO product_variants (product_id, color_id, size)
SELECT DISTINCT p.id, c.id, NULLIF(i.size, '-')::SMALLINT
FROM raw_items i
JOIN products p ON p.article = i.article
JOIN colors c   ON c.name = i.color;

INSERT INTO orders (id, order_date, address_id, employee_id, payment_method_id, status_id)
SELECT r.order_id, to_date(r.order_date, 'DD.MM.YYYY'), a.id, e.id, pm.id, s.id
FROM raw_orders r
JOIN customers c        ON c.full_name = r.customer
JOIN addresses a        ON a.customer_id = c.id AND a.address = r.delivery_address
JOIN employees e        ON e.full_name = r.seller
JOIN payment_methods pm ON pm.name = r.payment_method
JOIN order_statuses s   ON s.name = r.status;

INSERT INTO order_items (order_id, variant_id, quantity, unit_price)
SELECT i.order_id, v.id, i.quantity::INT, i.price::NUMERIC
FROM raw_items i
JOIN products p         ON p.article = i.article
JOIN colors c           ON c.name = i.color
JOIN product_variants v ON v.product_id = p.id AND v.color_id = c.id
                       AND v.size IS NOT DISTINCT FROM NULLIF(i.size, '-')::SMALLINT;

DROP TABLE raw_items;

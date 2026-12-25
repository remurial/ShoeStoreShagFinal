CREATE TABLE users (
    id            SERIAL PRIMARY KEY,
    login         VARCHAR(50)  NOT NULL UNIQUE,
    password_hash VARCHAR(200) NOT NULL,
    role          VARCHAR(20)  NOT NULL CHECK (role IN ('admin', 'manager', 'customer')),
    customer_id   INT UNIQUE REFERENCES customers(id)
);

ALTER TABLE product_variants ADD COLUMN stock INT NOT NULL DEFAULT 10 CHECK (stock >= 0);
ALTER TABLE products ADD COLUMN is_active BOOLEAN NOT NULL DEFAULT TRUE;
ALTER TABLE orders ALTER COLUMN employee_id DROP NOT NULL;

CREATE SEQUENCE orders_id_seq OWNED BY orders.id;
SELECT setval('orders_id_seq', (SELECT max(id) FROM orders));
ALTER TABLE orders ALTER COLUMN id SET DEFAULT nextval('orders_id_seq');

INSERT INTO order_statuses (name) VALUES ('Новый'), ('Отправлен'), ('Отменён');

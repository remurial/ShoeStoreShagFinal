CREATE TABLE customers (
    id        SERIAL PRIMARY KEY,
    full_name VARCHAR(100) NOT NULL UNIQUE
);

CREATE TABLE customer_phones (
    id          SERIAL PRIMARY KEY,
    customer_id INT NOT NULL REFERENCES customers(id) ON DELETE CASCADE,
    phone       VARCHAR(20) NOT NULL UNIQUE
);

CREATE TABLE addresses (
    id          SERIAL PRIMARY KEY,
    customer_id INT NOT NULL REFERENCES customers(id) ON DELETE CASCADE,
    address     VARCHAR(200) NOT NULL,
    UNIQUE (customer_id, address)
);

CREATE TABLE employees (
    id        SERIAL PRIMARY KEY,
    full_name VARCHAR(100) NOT NULL UNIQUE
);

CREATE TABLE payment_methods (
    id   SERIAL PRIMARY KEY,
    name VARCHAR(30) NOT NULL UNIQUE
);

CREATE TABLE order_statuses (
    id   SERIAL PRIMARY KEY,
    name VARCHAR(30) NOT NULL UNIQUE
);

CREATE TABLE brands (
    id   SERIAL PRIMARY KEY,
    name VARCHAR(50) NOT NULL UNIQUE
);

CREATE TABLE categories (
    id   SERIAL PRIMARY KEY,
    name VARCHAR(50) NOT NULL UNIQUE
);

CREATE TABLE colors (
    id   SERIAL PRIMARY KEY,
    name VARCHAR(30) NOT NULL UNIQUE
);

CREATE TABLE products (
    id          SERIAL PRIMARY KEY,
    article     VARCHAR(20)   NOT NULL UNIQUE,
    name        VARCHAR(100)  NOT NULL,
    brand_id    INT           NOT NULL REFERENCES brands(id),
    category_id INT           NOT NULL REFERENCES categories(id),
    price       NUMERIC(10,2) NOT NULL CHECK (price > 0)
);

CREATE TABLE product_variants (
    id         SERIAL PRIMARY KEY,
    product_id INT NOT NULL REFERENCES products(id),
    color_id   INT NOT NULL REFERENCES colors(id),
    size       SMALLINT CHECK (size BETWEEN 15 AND 50),
    UNIQUE NULLS NOT DISTINCT (product_id, color_id, size)
);

CREATE TABLE orders (
    id                INT PRIMARY KEY,
    order_date        DATE NOT NULL,
    address_id        INT  NOT NULL REFERENCES addresses(id),
    employee_id       INT  NOT NULL REFERENCES employees(id),
    payment_method_id INT  NOT NULL REFERENCES payment_methods(id),
    status_id         INT  NOT NULL REFERENCES order_statuses(id)
);

CREATE TABLE order_items (
    order_id   INT           NOT NULL REFERENCES orders(id) ON DELETE CASCADE,
    variant_id INT           NOT NULL REFERENCES product_variants(id),
    quantity   INT           NOT NULL CHECK (quantity > 0),
    unit_price NUMERIC(10,2) NOT NULL CHECK (unit_price > 0),
    PRIMARY KEY (order_id, variant_id)
);

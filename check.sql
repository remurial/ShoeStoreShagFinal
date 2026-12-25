\encoding UTF8
SELECT o.id AS "Заказ", c.full_name AS "Покупатель",
       sum(i.quantity) AS "Штук", sum(i.quantity * i.unit_price) AS "Сумма"
FROM orders o
JOIN addresses a   ON a.id = o.address_id
JOIN customers c   ON c.id = a.customer_id
JOIN order_items i ON i.order_id = o.id
GROUP BY o.id, c.full_name
ORDER BY o.id;

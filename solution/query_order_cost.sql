-- Модуль 3: полная стоимость заказа покупателя = Σ (кол-во изделия × Σ (норма расхода × цена материала/операции))
SELECT o.order_id                                              AS order_id,
       c.customer_name                                         AS customer,
       ROUND(SUM(oi.quantity * s.qty * mp.price), 2)           AS total_cost
FROM orders o
JOIN customer       c  ON c.customer_id = o.customer_id
JOIN order_item     oi ON oi.order_id   = o.order_id
JOIN specification  s  ON s.product_id  = oi.product_id
JOIN material_price mp ON mp.material_id = s.material_id
GROUP BY o.order_id, c.customer_name
ORDER BY o.order_id;

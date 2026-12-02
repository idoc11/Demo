"""Создаёт БД (SQLite) по ER-диаграмме и импортирует JSON. Результат: furniture.db + database_sys.sql"""
import json, sqlite3, os
SRC = "/tmp/claude-0/work/БУ/Задание 2/Прил_2_ОЗ_КИМ_09.02.07-5-2027"
L = lambda n: (lambda d: d["records"] if isinstance(d, dict) else d)(json.load(open(f"{SRC}/{n}.json", encoding="utf-8")))

SCHEMA = """
PRAGMA foreign_keys = ON;
CREATE TABLE customer_type (customer_type_id INTEGER PRIMARY KEY, type_name TEXT NOT NULL UNIQUE);
CREATE TABLE customer (customer_id TEXT PRIMARY KEY, customer_name TEXT NOT NULL, inn TEXT, address TEXT, phone TEXT,
    customer_type_id INTEGER NOT NULL REFERENCES customer_type(customer_type_id));
CREATE TABLE order_status (status_id INTEGER PRIMARY KEY, status_name TEXT NOT NULL UNIQUE);
CREATE TABLE orders (order_id INTEGER PRIMARY KEY, customer_id TEXT NOT NULL REFERENCES customer(customer_id),
    order_date TEXT NOT NULL, status_id INTEGER NOT NULL REFERENCES order_status(status_id));
CREATE TABLE product_category (category_id INTEGER PRIMARY KEY, category_name TEXT NOT NULL UNIQUE);
CREATE TABLE product (product_id INTEGER PRIMARY KEY, product_name TEXT NOT NULL,
    category_id INTEGER REFERENCES product_category(category_id));
CREATE TABLE order_item (order_item_id INTEGER PRIMARY KEY, order_id INTEGER NOT NULL REFERENCES orders(order_id),
    product_id INTEGER NOT NULL REFERENCES product(product_id), quantity INTEGER NOT NULL CHECK (quantity > 0));
CREATE TABLE material_type (material_type_id INTEGER PRIMARY KEY, type_name TEXT NOT NULL UNIQUE);
CREATE TABLE material (material_id INTEGER PRIMARY KEY, material_name TEXT NOT NULL,
    material_type_id INTEGER NOT NULL REFERENCES material_type(material_type_id));
CREATE TABLE specification (specification_id INTEGER PRIMARY KEY, product_id INTEGER NOT NULL REFERENCES product(product_id),
    material_id INTEGER NOT NULL REFERENCES material(material_id), qty REAL NOT NULL CHECK (qty > 0),
    UNIQUE (product_id, material_id));
CREATE TABLE material_price (price_id INTEGER PRIMARY KEY, material_id INTEGER NOT NULL UNIQUE REFERENCES material(material_id),
    price REAL NOT NULL CHECK (price >= 0));
CREATE TABLE product_price (price_id INTEGER PRIMARY KEY, product_id INTEGER NOT NULL UNIQUE REFERENCES product(product_id),
    price REAL NOT NULL CHECK (price >= 0));
CREATE TABLE material_discount (discount_id INTEGER PRIMARY KEY, material_id INTEGER NOT NULL UNIQUE REFERENCES material(material_id),
    discount_percent REAL NOT NULL CHECK (discount_percent BETWEEN 0 AND 100));
CREATE TABLE product_discount (discount_id INTEGER PRIMARY KEY, product_id INTEGER NOT NULL UNIQUE REFERENCES product(product_id),
    discount_percent REAL NOT NULL CHECK (discount_percent BETWEEN 0 AND 100));
"""
def dict_ids(values):
    return {v: i + 1 for i, v in enumerate(sorted(set(values)))}

def build(path="furniture.db"):
    if os.path.exists(path): os.remove(path)
    db = sqlite3.connect(path); db.executescript(SCHEMA)
    cust, orders, items = L("Заказчики"), L("Заказы"), L("Позиции_заказов")
    prods, mats, spec, prices, disc = L("Товары"), L("Материалы"), L("Спецификация"), L("Цены"), L("Скидки")
    ct = dict_ids(c["type"] for c in cust); st = dict_ids(o["status"] for o in orders)
    cat = dict_ids(p["category"] for p in prods); mt = dict_ids(m["type"] for m in mats)
    for d, t, c1, c2 in [(ct, "customer_type", "customer_type_id", "type_name"), (st, "order_status", "status_id", "status_name"),
                         (cat, "product_category", "category_id", "category_name"), (mt, "material_type", "material_type_id", "type_name")]:
        db.executemany(f"INSERT INTO {t}({c1},{c2}) VALUES (?,?)", [(i, n) for n, i in d.items()])
    db.executemany("INSERT INTO customer VALUES (?,?,?,?,?,?)",
                   [(c["id"], c["name"], c["inn"] or None, c["addres"], c["phone"], ct[c["type"]]) for c in cust])
    db.executemany("INSERT INTO orders VALUES (?,?,?,?)", [(o["id"], o["customer_id"], o["order_date"], st[o["status"]]) for o in orders])
    # --- дубли первичных ключей в исходных данных: первая запись сохраняет id, вторая получает новый (max+1)
    def uniq(rows, key="id"):
        seen, nxt, out, remap = set(), max(r[key] for r in rows) + 1, [], {}
        for r in rows:
            r = dict(r)
            if r[key] in seen: remap[(r[key], json.dumps(r, sort_keys=True))] = nxt; r[key] = nxt; nxt += 1
            seen.add(r[key]); out.append(r)
        return out
    prods_u = uniq(prods); mats_u = uniq(mats); items_u = uniq(items)
    known = {p["id"] for p in prods_u}
    # товары 398/881/942 используются в заказах/спецификации/ценах, но отсутствуют в Товары.json -> заглушки
    missing = sorted(({i["product_id"] for i in items} | {s["product_id"] for s in spec} | {p["item_id"] for p in prices if p["item_type"] == "Товар"}) - known)
    db.executemany("INSERT INTO product_category VALUES (?,?)", [(max(cat.values()) + 1, "Не указана")])
    db.executemany("INSERT INTO product VALUES (?,?,?)", [(p["id"], p["name"], cat[p["category"]]) for p in prods_u]
                   + [(m, f"Товар №{m} (нет в справочнике)", max(cat.values()) + 1) for m in missing])
    db.executemany("INSERT INTO material VALUES (?,?,?)", [(m["id"], m["name"], mt[m["type"]]) for m in mats_u])
    db.executemany("INSERT INTO order_item VALUES (?,?,?,?)", [(i["id"], i["order_id"], i["product_id"], i["quantity"]) for i in items_u])
    db.executemany("INSERT INTO specification VALUES (?,?,?,?)", [(s["id"], s["product_id"], s["material_id"], s["qty"]) for s in spec])
    for p in prices:
        if p["item_type"] == "Товар": db.execute("INSERT INTO product_price VALUES (?,?,?)", (p["id"], p["item_id"], p["price"]))
        else: db.execute("INSERT INTO material_price VALUES (?,?,?)", (p["id"], p["item_id"], p["price"]))
    seen = set()
    for d in disc:
        if d["id"] in seen: continue            # полный дубликат записи (id=15) пропускаем
        seen.add(d["id"])
        if d["item_type"] == "Товар": db.execute("INSERT INTO product_discount VALUES (?,?,?)", (d["id"], d["item_id"], d["discount_percent"]))
        else: db.execute("INSERT INTO material_discount VALUES (?,?,?)", (d["id"], d["item_id"], d["discount_percent"]))
    db.commit(); return db, missing

if __name__ == "__main__":
    db, missing = build(); print("missing products added:", missing)
    for t in [r[0] for r in db.execute("select name from sqlite_master where type='table'")]:
        print(t, db.execute(f"select count(*) from {t}").fetchone()[0])
    print(db.execute("PRAGMA foreign_key_check").fetchall())
    open("database_sys.sql", "w", encoding="utf-8").write("\n".join(db.iterdump()))

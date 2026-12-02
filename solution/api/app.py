"""Модуль 5: API заметок. GET /notes -> обработанные данные. SQLite, Flask."""
import os, sqlite3
from datetime import datetime
from flask import Flask, jsonify, request

DB_PATH = os.environ.get("NOTES_DB", os.path.join(os.path.dirname(__file__), "notes.db"))
app = Flask(__name__)
app.json.ensure_ascii = False          # кириллица читаемо
app.json.sort_keys = False

def get_conn():
    return sqlite3.connect(DB_PATH)

def init_db():
    with get_conn() as db:
        db.executescript("""
        CREATE TABLE IF NOT EXISTS users (Id INTEGER PRIMARY KEY, login TEXT NOT NULL UNIQUE);
        CREATE TABLE IF NOT EXISTS notes (
            Id INTEGER PRIMARY KEY, Title TEXT NOT NULL, Content TEXT NOT NULL,
            Id_user INTEGER NOT NULL REFERENCES users(Id), created_at TEXT NOT NULL);""")
        if not db.execute("SELECT 1 FROM notes").fetchone():
            db.executemany("INSERT INTO users VALUES (?,?)", [(1, "user25"), (2, "admin"), (3, "ivanov")])
            db.executemany("INSERT INTO notes VALUES (?,?,?,?,?)", [
                (1, "Конференция ИТ", "Подготовить доклад", 1, "2027-03-15"),
                (2, "Совещание", "Обсудить сроки проекта", 2, "2027-03-16"),
                (3, "Покупки", "Молоко, хлеб", 3, "2027-04-01"),
                (4, "Отчёт", "Сдать до пятницы", 1, "2027-04-10"),
                (5, "Идея", "Сделать API заметок", 2, "2027-05-02")])

def format_note(row):
    note_id, title, content, login, created = row
    return {"id": note_id,
            "title_user": f"{title} - {login}",                       # «{title} - {login}»
            "content": content,                                        # без изменений
            "formatted_date": datetime.strptime(created, "%Y-%m-%d").strftime("%d.%m.%Y")}  # ДД.ММ.ГГГГ

@app.get("/notes")
@app.get("/api/notes")
def get_notes():
    # 400: любые неожиданные параметры / нечисловой user_id
    allowed = {"user_id"}
    unknown = set(request.args) - allowed
    if unknown:
        return jsonify({"error": f"Неизвестные параметры: {', '.join(sorted(unknown))}"}), 400
    sql = "SELECT n.Id, n.Title, n.Content, u.login, n.created_at FROM notes n JOIN users u ON u.Id = n.Id_user"
    params = []
    if "user_id" in request.args:
        try:
            params.append(int(request.args["user_id"]))
        except ValueError:
            return jsonify({"error": "Параметр user_id должен быть целым числом"}), 400
        sql += " WHERE n.Id_user = ?"
    try:
        if request.headers.get("X-Simulate-Error") == "db":            # для теста статуса 500 в коллекции
            raise sqlite3.OperationalError("simulated failure")
        with get_conn() as db:
            rows = db.execute(sql + " ORDER BY n.Id", params).fetchall()
        return jsonify([format_note(r) for r in rows]), 200            # пусто -> [] и 200
    except Exception:                                                  # сбой БД и т.п.
        return jsonify({"error": "Ошибка подключения к базе данных"}), 500

if __name__ == "__main__":
    init_db()
    app.run(port=5000)

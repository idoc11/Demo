"""Модуль 4 (ядро): авторизация, блокировка после 3 неудач подряд, админ-функции. Не зависит от GUI."""
import hashlib, sqlite3

MSG_BAD = "Вы ввели неверный логин или пароль. Пожалуйста проверьте ещё раз введенные данные"
MSG_OK = "Вы успешно авторизовались"
MSG_BLOCKED = "Вы заблокированы. Обратитесь к администратору"
MAX_FAILS = 3

def hash_pw(p): return hashlib.sha256(p.encode()).hexdigest()

class AuthService:
    def __init__(self, db):
        self.db = db
        db.executescript("""CREATE TABLE IF NOT EXISTS users (
            user_id INTEGER PRIMARY KEY AUTOINCREMENT, login TEXT NOT NULL UNIQUE, password_hash TEXT NOT NULL,
            role TEXT NOT NULL CHECK (role IN ('Администратор','Пользователь')),
            is_blocked INTEGER NOT NULL DEFAULT 0, failed_attempts INTEGER NOT NULL DEFAULT 0)""")

    def register_failure(self, login):
        """Неверный пароль ИЛИ неверно собранная капча — общий счётчик подряд."""
        self.db.execute("UPDATE users SET failed_attempts=failed_attempts+1 WHERE login=?", (login,))
        self.db.execute("UPDATE users SET is_blocked=1 WHERE login=? AND failed_attempts>=?", (login, MAX_FAILS))
        self.db.commit()

    def login(self, login, password, captcha_ok):
        if not login.strip() or not password: return False, "Поля «Логин» и «Пароль» обязательны для заполнения", None
        row = self.db.execute("SELECT password_hash, role, is_blocked FROM users WHERE login=?", (login,)).fetchone()
        if row and row[2]: return False, MSG_BLOCKED, None
        if not captcha_ok:
            self.register_failure(login)
            return False, "Пазл собран неверно. Соберите изображение правильно и повторите попытку", None
        if not row or row[0] != hash_pw(password):
            self.register_failure(login)
            blocked = self.db.execute("SELECT is_blocked FROM users WHERE login=?", (login,)).fetchone()
            return False, (MSG_BLOCKED if blocked and blocked[0] else MSG_BAD), None
        self.db.execute("UPDATE users SET failed_attempts=0 WHERE login=?", (login,)); self.db.commit()
        return True, MSG_OK, row[1]

    # --- админ ---
    def add_user(self, login, password, role):
        if self.db.execute("SELECT 1 FROM users WHERE login=?", (login,)).fetchone():
            return False, f"Пользователь с логином «{login}» уже существует. Укажите другой логин"
        self.db.execute("INSERT INTO users(login,password_hash,role) VALUES (?,?,?)", (login, hash_pw(password), role)); self.db.commit()
        return True, "Пользователь добавлен"

    def update_user(self, user_id, login=None, password=None, role=None, unblock=False):
        if login and self.db.execute("SELECT 1 FROM users WHERE login=? AND user_id<>?", (login, user_id)).fetchone():
            return False, "Логин уже занят другим пользователем"
        for col, val in (("login", login), ("password_hash", hash_pw(password) if password else None), ("role", role)):
            if val: self.db.execute(f"UPDATE users SET {col}=? WHERE user_id=?", (val, user_id))
        if unblock: self.db.execute("UPDATE users SET is_blocked=0, failed_attempts=0 WHERE user_id=?", (user_id,))
        self.db.commit(); return True, "Данные пользователя обновлены"

def puzzle_is_correct(user_order, correct_order):
    """Капча: пользователь переставляет N фрагментов картинки; верно, если порядок совпал с исходным."""
    return list(user_order) == list(correct_order)

if __name__ == "__main__":
    s = AuthService(sqlite3.connect(":memory:")); s.add_user("admin", "123", "Администратор"); s.add_user("ivan", "pw", "Пользователь")
    assert s.login("ivan", "pw", True)[:2] == (True, MSG_OK)
    assert s.login("ivan", "bad", True)[1] == MSG_BAD and s.login("ivan", "pw", False)[0] is False
    assert s.login("ivan", "bad", True)[1] == MSG_BLOCKED                       # 3-я неудача подряд -> блокировка
    assert s.login("ivan", "pw", True)[1] == MSG_BLOCKED                        # даже с верным паролем
    assert s.add_user("ivan", "x", "Пользователь")[0] is False                  # дубль логина
    s.update_user(2, unblock=True); assert s.login("ivan", "pw", True)[0] is True
    assert puzzle_is_correct([0,1,2,3],[0,1,2,3]) and not puzzle_is_correct([1,0,2,3],[0,1,2,3])
    print("all auth tests passed")

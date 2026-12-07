const translations = new Map([
    ["Nickname already exists.", "Этот никнейм уже занят."],
    ["Invalid nickname or password.", "Неверный никнейм или пароль."],
    ["Invalid password", "Текущий пароль указан неверно."],
    ["Enter a nickname.", "Введите никнейм."],
    ["Enter both the current and new passwords.", "Введите текущий и новый пароли."],
    ["Invalid Nickname or Password", "Введите никнейм и пароль."],
    ["Your account is blocked. Please contact support.", "Аккаунт заблокирован."]
]);

export async function api(path, method = "GET", body) {
    const options = { method, cache: "no-store", credentials: "same-origin" };
    if (body !== undefined) {
        options.headers = { "Content-Type": "application/json" };
        options.body = JSON.stringify(body);
    }
    let response;
    try {
        response = await fetch("/api/player" + path, options);
    } catch {
        throw new Error("Нет соединения с сервером. Попробуйте ещё раз.");
    }
    if (!response.ok) {
        const detail = await response.text();
        const error = new Error(translations.get(detail) || `Запрос не выполнен (HTTP ${response.status}).`);
        error.status = response.status;
        throw error;
    }
    if (response.status !== 204) return response.json();
}

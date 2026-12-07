import { api } from "./api.js";

const account = document.querySelector("#account");
const loading = document.querySelector("#loading");
const message = document.querySelector("#message");
let player;

function showPlayer(profile) {
    player = profile;
    document.querySelector("#player-name").textContent = profile.nickname;
    document.querySelector("#balance").textContent = profile.balance.toLocaleString("ru-RU");
}

window.addEventListener("pagehide", () => {
    account.hidden = true;
    loading.hidden = false;
});

window.addEventListener("pageshow", async () => {
    try {
        showPlayer(await api("/me"));
        loading.hidden = true;
        account.hidden = false;
    } catch (error) {
        if (error.status === 401) location.replace("/?mode=login");
        else loading.textContent = error.message;
    }
});

function showError(error) {
    if (error.status === 401) location.replace("/?mode=login");
    else message.textContent = error.message;
}

function onSubmit(id, action) {
    const form = document.getElementById(id);
    form.addEventListener("submit", async event => {
        event.preventDefault();
        const button = form.querySelector("button");
        if (button.disabled) return;
        button.disabled = true;
        message.textContent = "";
        try {
            await action(Object.fromEntries(new FormData(form)));
            form.reset();
        } catch (error) {
            showError(error);
        } finally {
            button.disabled = false;
        }
    });
}

onSubmit("nickname-form", async fields => {
    await api(`/${player.id}/nickname`, "PATCH", fields);
    showPlayer(await api("/me"));
    message.textContent = "Никнейм изменён.";
});

onSubmit("password-form", async fields => {
    await api(`/${player.id}/password`, "PATCH", fields);
    message.textContent = "Пароль изменён.";
});

onSubmit("delete-form", async () => {
    await api(`/${player.id}`, "DELETE");
    location.replace("/");
});

document.querySelector("#logout").addEventListener("click", async () => {
    try {
        await api("/logout", "POST");
        location.replace("/?mode=login");
    } catch (error) {
        showError(error);
    }
});

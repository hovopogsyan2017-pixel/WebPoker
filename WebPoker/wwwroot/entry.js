import { api } from "./api.js";

const form = document.querySelector("#credentials");
const title = document.querySelector("#form-title");
const submit = document.querySelector("#submit");
const message = document.querySelector("#message");
const loginLink = document.querySelector("#login-link");
const registerLink = document.querySelector("#register-link");
let login = new URLSearchParams(location.search).get("mode") === "login";

function showMode() {
    title.textContent = login ? "Sign in" : "Sign up";
    submit.textContent = login ? "Sign in" : "Create account";
    form.elements.password.autocomplete = login ? "current-password" : "new-password";
    (login ? registerLink : loginLink).removeAttribute("aria-current");
    (login ? loginLink : registerLink).setAttribute("aria-current", "page");
}

showMode();
form.addEventListener("submit", async event => {
    event.preventDefault();
    if (submit.disabled) return;
    submit.disabled = true;
    message.textContent = "";
    const nickname = form.elements.nickname.value.trim();
    const password = form.elements.password.value;
    try {
        if (login) {
            await api("/login", "POST", { nickname, password });
            location.replace("/account.html");
        } else {
            await api("", "POST", { nickname, password });
            login = true;
            history.replaceState(null, "", loginLink.href);
            showMode();
            form.elements.password.value = "";
            form.elements.password.focus();
            message.textContent = "Account created. Enter your password to sign in.";
        }
    } catch (error) {
        message.textContent = error.message;
    } finally {
        submit.disabled = false;
    }
});

window.addEventListener("pageshow", async () => {
    try {
        await api("/me");
        location.replace("/account.html");
    } catch (error) {
        if (error.status !== 401) message.textContent = error.message;
    }
});

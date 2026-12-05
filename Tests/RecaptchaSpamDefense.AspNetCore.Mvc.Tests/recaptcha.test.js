// Offline DOM/API harness: exercises the shipped script, never calls Google.
const { test } = require("node:test");
const assert = require("node:assert/strict");
const fs = require("node:fs");
const vm = require("node:vm");
const path = require("node:path");
const source = fs.readFileSync(path.join(__dirname, "../../Package/RecaptchaSpamDefense.AspNetCore.Mvc/wwwroot/recaptcha.js"), "utf8");

function harness(versions = ["V3"], failLoad = false) {
    const renders = [], executes = [], scripts = [];
    const nodes = versions.map(version => {
        const token = { value: "" }, error = { textContent: "", hidden: true };
        const listeners = {};
        const form = {
            listeners, valid: true, submissions: [],
            querySelectorAll: () => [element],
            addEventListener(name, fn) { (listeners[name] ??= []).push(fn); },
            setAttribute() {}, removeAttribute() {}, checkValidity() { return this.valid; },
            async submit(submitter) {
                const event = { submitter, defaultPrevented: false, preventDefault() { this.defaultPrevented = true; } };
                for (const fn of listeners.submit ?? []) await fn(event);
                if (!event.defaultPrevented) this.submissions.push({ token: token.value, submitter });
            },
            requestSubmit(submitter) {
                const event = { submitter, defaultPrevented: false, preventDefault() { this.defaultPrevented = true; } };
                // Native requestSubmit dispatch is synchronous; form data is captured afterward.
                for (const fn of listeners.submit ?? []) fn(event);
                if (!event.defaultPrevented) this.submissions.push({ token: token.value, submitter });
            }
        };
        const element = {
            dataset: { rsd: version, sitekey: `${version}-key`, action: "contact_submit" },
            closest: () => form,
            querySelector(selector) { return selector.includes("token") ? token : selector.includes("error") ? error : element; }
        };
        return { element, form, token, error, button: { form, disabled: false } };
    });
    const api = {
        ready: fn => fn(),
        render(element, options) { renders.push({ element, options }); return renders.length - 1; },
        reset() {},
        execute(id, options) { executes.push({ id, options }); return Promise.resolve(`fresh-${executes.length}`); }
    };
    const window = {};
    const document = {
        readyState: "complete",
        querySelectorAll: () => nodes.map(n => n.element),
        querySelector: () => scripts[0],
        createElement: () => ({}),
        head: { appendChild(script) {
            scripts.push(script);
            if (failLoad) { script.onerror(); return; }
            window.grecaptcha = api;
            window.recaptchaSpamDefenseLoaded();
        } }
    };
    const context = vm.createContext({ window, document, setTimeout, clearTimeout, console });
    vm.runInContext(source, context);
    return { nodes, renders, executes, scripts, api, window, context };
}

test("mixed V2 and V3 forms use one loader and independent widget IDs", async () => {
    const h = harness(["V2", "V3", "V3"]);
    await new Promise(setImmediate);
    assert.equal(h.scripts.length, 1);
    assert.match(h.scripts[0].src, /render=explicit/);
    assert.deepEqual(h.renders.map(r => r.options.sitekey), ["V2-key", "V3-key", "V3-key"]);
    assert.deepEqual(h.renders.map(r => r.options.size), ["normal", "invisible", "invisible"]);
    await h.nodes[2].form.submit(h.nodes[2].button);
    assert.equal(h.executes[0].id, 2);
    assert.equal(h.executes[0].options.action, "contact_submit");
    assert.equal(h.nodes[0].form.submissions.length, 0);
    vm.runInContext(source, h.context);
    h.window.recaptchaSpamDefense.init();
    assert.equal(h.scripts.length, 1);
    assert.equal(h.renders.length, 3);
});

test("V2 blocks missing/expired tokens and posts a completed checkbox token", async () => {
    const h = harness(["V2"]);
    const n = h.nodes[0];
    await new Promise(setImmediate);
    await n.form.submit(n.button);
    assert.equal(n.form.submissions.length, 0);
    h.renders[0].options.callback("checkbox-token");
    await n.form.submit(n.button);
    assert.equal(n.form.submissions[0].token, "checkbox-token");
    h.renders[0].options["expired-callback"]();
    await n.form.submit(n.button);
    assert.equal(n.form.submissions.length, 1);
    assert.match(n.error.textContent, /checkbox/);
    assert.equal(h.executes.length, 0);
});

test("V3 executes only on submit, generates fresh tokens, and preserves submitter", async () => {
    const h = harness(), n = h.nodes[0];
    await new Promise(setImmediate);
    assert.equal(h.executes.length, 0);
    await n.form.submit(n.button);
    await n.form.submit(n.button);
    assert.deepEqual(n.form.submissions.map(s => s.token), ["fresh-1", "fresh-2"]);
    assert.equal(n.form.submissions[0].submitter, n.button);
    assert.equal(n.button.disabled, false);
    assert.equal(n.token.value, "");
});

test("V3 coalesces double clicks while generation is pending", async () => {
    const h = harness(), n = h.nodes[0];
    let release;
    h.api.execute = () => new Promise(resolve => { release = resolve; });
    const first = n.form.submit(n.button);
    await new Promise(setImmediate);
    await n.form.submit(n.button);
    assert.equal(n.form.submissions.length, 0);
    assert.equal(n.button.disabled, true);
    release("fresh-token");
    await first;
    assert.equal(n.form.submissions.length, 1);
});

test("V3 failures block submission and allow retry", async () => {
    const h = harness(), n = h.nodes[0];
    const execute = h.api.execute;
    h.api.execute = () => Promise.reject(new Error("network failed"));
    await n.form.submit(n.button);
    assert.equal(n.form.submissions.length, 0);
    assert.equal(n.token.value, "");
    assert.match(n.error.textContent, /network failed/);
    assert.equal(n.button.disabled, false);
    h.api.execute = execute;
    await n.form.submit(n.button);
    assert.equal(n.form.submissions.length, 1);
});

test("invalid forms and canceled resubmissions cannot reuse tokens", async () => {
    const h = harness(), n = h.nodes[0];
    n.form.valid = false;
    await n.form.submit(n.button);
    assert.equal(h.executes.length, 0);
    n.form.valid = true;
    n.form.addEventListener("submit", event => event.preventDefault());
    await n.form.submit(n.button);
    await n.form.submit(n.button);
    assert.equal(n.form.submissions.length, 0);
    assert.equal(h.executes.length, 2);
    assert.equal(n.token.value, "");
});

test("Google loader errors never submit V3 and show a recoverable error", async () => {
    const h = harness(["V3"], true), n = h.nodes[0];
    await new Promise(setImmediate);
    await n.form.submit(n.button);
    assert.equal(n.form.submissions.length, 0);
    assert.equal(h.executes.length, 0);
    assert.equal(n.button.disabled, false);
    assert.match(n.error.textContent, /could not load/);
});

test("V2 error callback clears a previously completed token", async () => {
    const h = harness(["V2"]), n = h.nodes[0];
    await new Promise(setImmediate);
    h.renders[0].options.callback("old-token");
    h.renders[0].options["error-callback"]();
    assert.equal(n.token.value, "");
    await n.form.submit(n.button);
    assert.equal(n.form.submissions.length, 0);
});

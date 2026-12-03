let controller;

export function attach(reference) {
    dispose();
    controller = new AbortController();
    const signal = controller.signal;
    let invoking = false;
    document.addEventListener("keydown", async event => {
        if (event.defaultPrevented || event.repeat || event.isComposing || invoking ||
            !(event.ctrlKey || event.metaKey) || event.altKey || event.key.toLowerCase() !== "s" ||
            document.querySelector(".mud-dialog, dialog[open]")) return;
        event.preventDefault();
        invoking = true;
        try {
            await reference.invokeMethodAsync("SaveShortcutAsync");
        } catch (error) {
            if (!signal.aborted) throw error;
        } finally {
            invoking = false;
        }
    }, { signal });
}

export function scrollFieldIntoView(selectedFieldKey, ancestorKeys) {
    if (!selectedFieldKey) return;
    const container = document.querySelector(".document-review-page .document-review-fields-container");
    if (!container) return;

    const path = Array.isArray(ancestorKeys) ? ancestorKeys : [];

    const tryScroll = (attempt = 0) => {
        expandAncestors(container, path);

        const target = findFieldElement(container, selectedFieldKey)
            ?? container.querySelector(".review-field-row--selected, .tree-list-row[aria-selected='true'], [aria-selected='true'], .mud-selected, .mud-theme-primary, .rfl-selected, .rwf-selected");

        if (!target) {
            if (attempt < 18) requestAnimationFrame(() => tryScroll(attempt + 1));
            return;
        }

        const scrollHost = findScrollParent(target, container);
        target.scrollIntoView({ behavior: "auto", block: "nearest", inline: "nearest" });

        if (scrollHost && scrollHost !== document.body && scrollHost !== document.documentElement) {
            const hostRect = scrollHost.getBoundingClientRect();
            const targetRect = target.getBoundingClientRect();
            if (targetRect.top < hostRect.top || targetRect.bottom > hostRect.bottom) {
                scrollHost.scrollTop += targetRect.top - hostRect.top - hostRect.height / 3;
            }
        }
    };

    requestAnimationFrame(() => tryScroll());
}

function findFieldElement(container, key) {
    const encodedKey = cssEscapeValue(key);
    const selectors = [
        `[data-key='${encodedKey}']`,
        `[data-field-key='${encodedKey}']`,
        `[data-review-key='${encodedKey}']`,
        `[data-item-key='${encodedKey}']`,
        `[data-id='${encodedKey}']`,
        `[data-value='${encodedKey}']`
    ];

    for (const selector of selectors) {
        const match = container.querySelector(selector);
        if (match) return match;
    }

    return null;
}

function expandAncestors(container, ancestorKeys) {
    for (const key of ancestorKeys) {
        const row = findFieldElement(container, key);
        if (!row) continue;

        const toggle = row.querySelector(".tree-toggle[aria-expanded='false'], button.tree-toggle[aria-expanded='false'], [aria-expanded='false'].tree-toggle")
            ?? row.querySelector("button[aria-expanded='false']");

        if (toggle) {
            toggle.dispatchEvent(new MouseEvent("click", { bubbles: true, cancelable: true }));
        }
    }
}

function findScrollParent(element, fallback) {
    for (let current = element?.parentElement; current; current = current.parentElement) {
        const style = getComputedStyle(current);
        const overflowY = style.overflowY;
        if ((overflowY === "auto" || overflowY === "scroll") && current.scrollHeight > current.clientHeight) {
            return current;
        }
    }

    return fallback;
}

function cssEscapeValue(value) {
    if (typeof CSS !== "undefined" && typeof CSS.escape === "function") {
        return CSS.escape(value);
    }

    return value.replace(/\\/g, "\\\\").replace(/'/g, "\\'");
}

export function dispose() {
    controller?.abort();
    controller = undefined;
}

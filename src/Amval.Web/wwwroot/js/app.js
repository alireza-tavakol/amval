const statusEl = document.getElementById("status");
const messageEl = document.getElementById("message");
const reloadButton = document.getElementById("reload");

async function loadMessages() {
  reloadButton.disabled = true;
  statusEl.hidden = false;
  statusEl.classList.remove("error");
  statusEl.textContent = "در حال دریافت پیام...";
  messageEl.hidden = true;

  try {
    const response = await fetch(`${window.AMVAL_CONFIG.apiBaseUrl}/api/messages`, {
      headers: { Accept: "application/json" }
    });

    if (!response.ok) {
      throw new Error(`HTTP ${response.status}`);
    }

    const data = await response.json();
    const rows = Array.isArray(data) ? data : [];
    const titles = rows
      .map((row) => row.title ?? row.Title)
      .filter((title) => typeof title === "string" && title.length > 0);

    if (titles.length === 0) {
      throw new Error("empty message");
    }

    messageEl.textContent = titles.join("\n");
    messageEl.hidden = false;
    statusEl.textContent = "محتوای جدول message از Web API دریافت شد.";
  } catch (error) {
    statusEl.classList.add("error");
    statusEl.textContent = "دریافت پیام از Web API ناموفق بود. سرویس API را بررسی کنید.";
    console.error(error);
  } finally {
    reloadButton.disabled = false;
  }
}

reloadButton.addEventListener("click", loadMessages);
loadMessages();

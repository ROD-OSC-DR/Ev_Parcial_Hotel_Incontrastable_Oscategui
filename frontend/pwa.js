(() => {
  let deferredInstallPrompt = null;
  let installButton;
  let installDialog;

  const isStandalone = () => window.matchMedia("(display-mode: standalone)").matches || window.navigator.standalone === true;

  function createInstallInterface() {
    if (isStandalone || document.querySelector("[data-install-app]")) return;

    document.body.insertAdjacentHTML("beforeend", `
      <button class="pwa-install-button" type="button" data-install-app aria-label="Instalar Hotel Incontrastable">
        <span class="pwa-install-icon" aria-hidden="true">⇩</span>
        <span><small>DISPONIBLE SIN CONEXIÓN</small>Instalar app</span>
      </button>
      <dialog class="pwa-install-dialog" id="pwa-install-dialog" aria-labelledby="pwa-install-title">
        <button class="icon-button dialog-close" type="button" data-close-install aria-label="Cerrar">×</button>
        <p class="eyebrow">HOTEL INCONTRASTABLE</p>
        <h2 id="pwa-install-title">Llévanos <em>contigo.</em></h2>
        <p>Instala esta demo para abrirla como una app desde la pantalla de inicio y volver a consultarla incluso sin conexión.</p>
        <div class="pwa-install-steps">
          <span>1</span><p><strong>En Android</strong> abre el menú ⋮ de Chrome y elige <em>Instalar aplicación</em> o <em>Agregar a pantalla principal</em>.</p>
          <span>2</span><p><strong>En computadora</strong> busca el icono de instalación en la barra de direcciones de tu navegador.</p>
        </div>
        <button class="btn btn-primary-brand" type="button" data-close-install>Entendido <span aria-hidden="true">→</span></button>
      </dialog>
      <div class="pwa-install-message" aria-live="polite" role="status"></div>
    `);

    installButton = document.querySelector("[data-install-app]");
    installDialog = document.querySelector("#pwa-install-dialog");
    installButton?.addEventListener("click", requestInstall);
    document.querySelectorAll("[data-close-install]").forEach(button => {
      button.addEventListener("click", () => installDialog?.close());
    });
  }

  function showMessage(message) {
    const element = document.querySelector(".pwa-install-message");
    if (!element) return;
    element.textContent = message;
    element.classList.add("is-visible");
    window.setTimeout(() => element.classList.remove("is-visible"), 4000);
  }

  async function requestInstall() {
    if (!deferredInstallPrompt) {
      installDialog?.showModal();
      return;
    }

    deferredInstallPrompt.prompt();
    const { outcome } = await deferredInstallPrompt.userChoice;
    deferredInstallPrompt = null;
    if (outcome === "accepted") showMessage("La instalación se está preparando.");
  }

  window.addEventListener("beforeinstallprompt", event => {
    event.preventDefault();
    deferredInstallPrompt = event;
    createInstallInterface();
  });

  window.addEventListener("appinstalled", () => {
    deferredInstallPrompt = null;
    installButton?.remove();
    installDialog?.close();
    showMessage("Hotel Incontrastable ya está instalado.");
  });

  window.addEventListener("load", () => {
    createInstallInterface();
    if ("serviceWorker" in navigator && window.isSecureContext) {
      navigator.serviceWorker.register("./service-worker.js", { updateViaCache: "none" })
        .catch(error => console.error("No se pudo registrar la aplicación instalable:", error));
    }
  });
})();

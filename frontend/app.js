const config = window.HOTEL_CONFIG || {};
const apiBaseUrl = typeof config.apiBaseUrl === "string" ? config.apiBaseUrl.replace(/\/+$/, "") : "";
const state = {
  categories: [],
  services: [],
  promotions: [],
  products: [],
  page: 1,
  totalPages: 0,
  total: 0,
  catalogRequestId: 0,
  details: new Map(),
  cart: new Map(),
  searchTimer: null,
  toastTimer: null,
  authSession: null,
  authMode: "signin",
  authAudience: "customer",
  myReservationsRequestId: 0,
  pendingBookingStart: false
};

document.body.insertAdjacentHTML("beforeend", `
  <dialog class="booking-dialog auth-dialog" id="auth-dialog" aria-labelledby="auth-title">
    <button class="icon-button dialog-close" type="button" data-close-auth aria-label="Cerrar">×</button>
    <div class="booking-heading">
      <p class="eyebrow">CUENTA HOTEL INCONTRASTABLE</p>
      <h2 id="auth-title">Inicia <em>sesión.</em></h2>
      <p id="auth-description">Accede para continuar con tu reserva.</p>
    </div>
    <form id="auth-form" novalidate>
      <div class="auth-audience-switch" id="auth-audience-switch" role="group" aria-label="Tipo de acceso">
        <button class="auth-audience-option is-active" type="button" data-auth-audience="customer" aria-pressed="true">Cliente</button>
        <button class="auth-audience-option" type="button" data-auth-audience="admin" aria-pressed="false">Administración</button>
      </div>
      <label class="form-label d-none" id="auth-name-field" for="auth-name">Nombre completo
        <input class="form-control" id="auth-name" name="name" autocomplete="name" maxlength="80">
      </label>
      <label class="form-label" id="auth-email-field" for="auth-email">Correo electrónico
        <input class="form-control" id="auth-email" name="email" type="email" autocomplete="email" required maxlength="120">
      </label>
      <label class="form-label" id="auth-password-field" for="auth-password">Contraseña
        <input class="form-control" id="auth-password" name="password" type="password" autocomplete="current-password" required minlength="8" maxlength="72">
      </label>
      <label class="form-label d-none" id="auth-password-confirm-field" for="auth-password-confirm">Confirma la nueva contraseña
        <input class="form-control" id="auth-password-confirm" name="passwordConfirm" type="password" autocomplete="new-password" minlength="8" maxlength="72">
      </label>
      <p class="form-message d-none" id="auth-message" role="status" aria-live="polite"></p>
      <button class="btn btn-primary-brand w-100" id="auth-submit" type="submit">Iniciar sesión</button>
      <button class="auth-mode-toggle" id="auth-forgot-password" type="button">¿Olvidaste tu contraseña?</button>
      <button class="auth-mode-toggle" id="auth-mode-toggle" type="button">¿No tienes cuenta? Regístrate</button>
    </form>
  </dialog>
  <dialog class="booking-dialog my-reservations-dialog" id="my-reservations-dialog" aria-labelledby="my-reservations-title">
    <button class="icon-button dialog-close" type="button" data-close-my-reservations aria-label="Cerrar mis reservas">×</button>
    <div class="booking-heading">
      <p class="eyebrow">TU CUENTA</p>
      <h2 id="my-reservations-title">Mis <em>reservas.</em></h2>
      <p>Solicitudes vinculadas a esta cuenta. Son solicitudes de demostración; no confirman disponibilidad ni pagos.</p>
    </div>
    <div id="my-reservations-content" class="my-reservations-content" role="status" aria-live="polite"></div>
  </dialog>
`);

const authDialog = document.querySelector("#auth-dialog");
const authForm = document.querySelector("#auth-form");
const authMessage = document.querySelector("#auth-message");
const authNameField = document.querySelector("#auth-name-field");
const authEmailField = document.querySelector("#auth-email-field");
const authPasswordField = document.querySelector("#auth-password-field");
const authPasswordConfirmField = document.querySelector("#auth-password-confirm-field");
const authPasswordInput = document.querySelector("#auth-password");
const authPasswordConfirmInput = document.querySelector("#auth-password-confirm");
const authForgotPassword = document.querySelector("#auth-forgot-password");
const authModeToggle = document.querySelector("#auth-mode-toggle");
const authAudienceSwitch = document.querySelector("#auth-audience-switch");
const authClient = typeof window.supabase?.createClient === "function" &&
  typeof config.supabaseUrl === "string" &&
  typeof config.supabasePublishableKey === "string" &&
  config.supabaseUrl &&
  config.supabasePublishableKey
  ? window.supabase.createClient(config.supabaseUrl, config.supabasePublishableKey)
  : null;

const elements = {
  filters: document.querySelector("#filters"),
  search: document.querySelector("#search-input"),
  category: document.querySelector("#category-filter"),
  guests: document.querySelector("#guest-filter"),
  sort: document.querySelector("#sort-filter"),
  catalogStatus: document.querySelector("#catalog-status"),
  categoriesError: document.querySelector("#categories-error"),
  roomGrid: document.querySelector("#room-grid"),
  emptyState: document.querySelector("#empty-state"),
  apiError: document.querySelector("#api-error"),
  apiErrorMessage: document.querySelector("#api-error-message"),
  pagination: document.querySelector("#pagination"),
  serviceGrid: document.querySelector("#service-grid"),
  servicesError: document.querySelector("#services-error"),
  offerList: document.querySelector("#offer-list"),
  offersError: document.querySelector("#offers-error"),
  cartDrawer: document.querySelector("#cart-drawer"),
  cartBackdrop: document.querySelector("#drawer-backdrop"),
  cartContent: document.querySelector("#cart-content"),
  cartSummary: document.querySelector("#cart-summary"),
  cartTotal: document.querySelector("#cart-total"),
  detailDialog: document.querySelector("#detail-dialog"),
  detailContent: document.querySelector("#detail-content"),
  bookingDialog: document.querySelector("#booking-dialog"),
  bookingForm: document.querySelector("#booking-form"),
  bookingError: document.querySelector("#booking-error"),
  bookingConfirmation: document.querySelector("#booking-confirmation"),
  myReservationsDialog: document.querySelector("#my-reservations-dialog"),
  myReservationsContent: document.querySelector("#my-reservations-content"),
  bookingGuests: document.querySelector("#booking-guests"),
  checkIn: document.querySelector("#check-in"),
  checkOut: document.querySelector("#check-out"),
  bookingCost: document.querySelector("#booking-cost"),
  toast: document.querySelector("#toast-message")
};

function escapeHtml(value) {
  return String(value ?? "").replace(/[&<>"']/g, (character) => ({
    "&": "&amp;",
    "<": "&lt;",
    ">": "&gt;",
    '"': "&quot;",
    "'": "&#39;"
  })[character]);
}

function formatPrice(value) {
  return new Intl.NumberFormat("es-PE", {
    style: "currency",
    currency: "PEN",
    maximumFractionDigits: 0
  }).format(value);
}

function safeImageUrl(value) {
  try {
    const imageUrl = new URL(value);
    if (imageUrl.protocol === "https:" && imageUrl.hostname === "images.unsplash.com") {
      return imageUrl.href;
    }
  } catch {
    return "./assets/room-placeholder.svg";
  }

  return "./assets/room-placeholder.svg";
}

async function requestJson(path, options = {}) {
  const { requiresAuth = false, ...requestOptions } = options;
  const headers = {
    Accept: "application/json",
    ...(requestOptions.body ? { "Content-Type": "application/json" } : {}),
    ...requestOptions.headers
  };
  if (requiresAuth) {
    if (!authClient) {
      throw new Error("Falta configurar Supabase Auth en el frontend.");
    }
    const { data, error } = await authClient.auth.getSession();
    if (error) throw new Error(error.message);
    if (!data.session) throw new Error("Inicia sesión para registrar una reserva.");
    state.authSession = data.session;
    headers.Authorization = `Bearer ${data.session.access_token}`;
  }

  let response;
  try {
    response = await fetch(`${apiBaseUrl}${path}`, {
      ...requestOptions,
      headers
    });
  } catch (error) {
    if (error instanceof TypeError) {
      throw new Error("No se pudo conectar con la API. Comprueba su disponibilidad y vuelve a intentarlo.");
    }
    throw error;
  }

  if (response.status === 204) return null;

  let body;
  try {
    body = await response.json();
  } catch (error) {
    if (error instanceof SyntaxError) {
      throw new Error(`La API respondió con un formato no válido (HTTP ${response.status}).`);
    }
    throw error;
  }

  if (!response.ok) {
    const validationErrors = body?.errors ? Object.values(body.errors).flat().join(" ") : "";
    throw new Error(body?.detail || body?.error || validationErrors || `La solicitud falló (HTTP ${response.status}).`);
  }

  return body;
}

function setAuthMode(mode) {
  state.authMode = mode;
  const isSignup = mode === "signup";
  const isRecoveryRequest = mode === "recovery-request";
  const isRecoveryUpdate = mode === "recovery-update";
  const isSignin = mode === "signin";
  const isAdminSignin = isSignin && state.authAudience === "admin";
  document.querySelector("#auth-title").innerHTML = isSignup
    ? "Crea tu <em>cuenta.</em>"
    : isRecoveryRequest
      ? "Recupera tu <em>cuenta.</em>"
      : isRecoveryUpdate
        ? "Cambia tu <em>contraseña.</em>"
        : isAdminSignin
          ? "Acceso <em>administrativo.</em>"
          : "Inicia <em>sesión.</em>";
  document.querySelector("#auth-description").textContent = isSignup
    ? "Regístrate para solicitar y consultar tus reservas."
    : isRecoveryRequest
      ? "Te enviaremos un enlace para restablecerla."
      : isRecoveryUpdate
        ? "Elige una contraseña nueva para tu cuenta."
        : isAdminSignin
          ? "Inicia sesión con una cuenta autorizada para abrir el panel de gestión."
          : "Accede para continuar con tu reserva.";
  document.querySelector("#auth-submit").textContent = isSignup
    ? "Crear cuenta"
    : isRecoveryRequest
      ? "Enviar enlace de recuperación"
      : isRecoveryUpdate
        ? "Guardar contraseña nueva"
        : isAdminSignin
          ? "Ingresar al panel admin"
          : "Iniciar sesión";
  authModeToggle.textContent = isSignup
    ? "¿Ya tienes cuenta? Inicia sesión"
    : isSignin
      ? "¿No tienes cuenta? Regístrate"
      : "Volver al inicio de sesión";
  authNameField.classList.toggle("d-none", !isSignup);
  authNameField.querySelector("input").required = isSignup;
  authEmailField.classList.toggle("d-none", isRecoveryUpdate);
  authEmailField.querySelector("input").required = !isRecoveryUpdate;
  authPasswordField.classList.toggle("d-none", isRecoveryRequest);
  authPasswordInput.required = !isRecoveryRequest;
  authPasswordInput.autocomplete = isSignup || isRecoveryUpdate ? "new-password" : "current-password";
  authPasswordConfirmField.classList.toggle("d-none", !isRecoveryUpdate);
  authPasswordConfirmInput.required = isRecoveryUpdate;
  authAudienceSwitch.classList.toggle("d-none", !isSignin && !isSignup);
  for (const option of authAudienceSwitch.querySelectorAll("[data-auth-audience]")) {
    const isSelected = option.dataset.authAudience === state.authAudience;
    option.classList.toggle("is-active", isSelected);
    option.setAttribute("aria-pressed", String(isSelected));
  }
  authForgotPassword.classList.toggle("d-none", !isSignin);
  authModeToggle.classList.toggle("d-none", isRecoveryUpdate || (isSignin && state.authAudience === "admin"));
  authMessage.classList.add("d-none");
  authMessage.textContent = "";
}

function setAuthAudience(audience) {
  if (audience !== "customer" && audience !== "admin") return;
  state.authAudience = audience;
  setAuthMode("signin");
}

function openAuthDialog(mode = "signin") {
  setAuthMode(mode);
  if (!authClient) {
    authMessage.textContent = "Configura SUPABASE_URL y SUPABASE_PUBLISHABLE_KEY en frontend/config.js para activar el acceso.";
    authMessage.classList.remove("d-none");
  }
  if (!authDialog.open) authDialog.showModal();
}

function renderAuthAction() {
  const button = document.querySelector("[data-auth-action]");
  if (!button) return;
  const user = state.authSession?.user;
  const email = user?.email || "";
  const displayName = String(user?.user_metadata?.full_name || "").trim() || email || "Sesión iniciada";
  let controls = button.closest("[data-auth-controls]");
  if (!controls) {
    controls = document.createElement("div");
    controls.className = "auth-controls";
    controls.dataset.authControls = "";
    const identity = document.createElement("span");
    identity.className = "auth-user-name";
    identity.dataset.authUser = "";
    identity.setAttribute("aria-live", "polite");
    const reservationsButton = document.createElement("button");
    reservationsButton.type = "button";
    reservationsButton.className = "btn btn-outline-brand btn-my-reservations";
    reservationsButton.dataset.openMyReservations = "";
    reservationsButton.textContent = "Mis reservas";
    button.before(controls);
    controls.append(identity, reservationsButton, button);
  }

  const identity = controls.querySelector("[data-auth-user]");
  const reservationsButton = controls.querySelector("[data-open-my-reservations]");
  if (!identity) {
    identity = document.createElement("span");
    identity.className = "auth-user-name";
    identity.dataset.authUser = "";
    identity.setAttribute("aria-live", "polite");
    controls.prepend(identity);
  }
  identity.textContent = user ? `Hola, ${displayName}` : "";
  identity.hidden = !user;
  reservationsButton.hidden = !user;
  button.textContent = user ? "Cerrar sesión" : "Iniciar sesión";
  button.setAttribute("aria-label", user ? `Cerrar sesión de ${displayName}` : "Iniciar sesión");
  button.title = email;
}

function clearMyReservations() {
  state.myReservationsRequestId += 1;
  elements.myReservationsContent.replaceChildren();
  if (elements.myReservationsDialog.open) elements.myReservationsDialog.close();
}

function appendReservationMessage(message, className = "my-reservations-message") {
  const paragraph = document.createElement("p");
  paragraph.className = className;
  paragraph.textContent = message;
  elements.myReservationsContent.replaceChildren(paragraph);
}

function renderMyReservations(reservations) {
  elements.myReservationsContent.replaceChildren();
  if (reservations.length === 0) {
    appendReservationMessage("Esta cuenta todavía no tiene solicitudes de reserva.");
    return;
  }

  for (const reservation of reservations) {
    const card = document.createElement("article");
    card.className = "my-reservation-card";

    const heading = document.createElement("div");
    heading.className = "my-reservation-heading";
    const title = document.createElement("h3");
    title.textContent = `Solicitud ${reservation.codigo}`;
    const status = document.createElement("span");
    status.className = "my-reservation-status";
    status.textContent = "Registrada";
    heading.append(title, status);
    card.append(heading);

    const rooms = document.createElement("ul");
    rooms.className = "my-reservation-rooms";
    for (const detail of reservation.detalleProductos || []) {
      const room = document.createElement("li");
      room.textContent = `${detail.nombre} · ${formatPrice(detail.precioAplicadoPorNoche)} por noche`;
      rooms.append(room);
    }
    card.append(rooms);

    const summary = document.createElement("dl");
    summary.className = "my-reservation-summary";
    const summaryItems = [
      ["Entrada", formatReservationDate(reservation.fechaEntrada)],
      ["Salida", formatReservationDate(reservation.fechaSalida)],
      ["Huéspedes", String(reservation.huespedes)],
      ["Total estimado", formatPrice(reservation.totalEstimado)]
    ];
    for (const [label, value] of summaryItems) {
      const item = document.createElement("div");
      const term = document.createElement("dt");
      term.textContent = label;
      const description = document.createElement("dd");
      description.textContent = value;
      item.append(term, description);
      summary.append(item);
    }
    card.append(summary);

    const created = document.createElement("p");
    created.className = "my-reservation-created";
    created.textContent = `Registrada el ${formatReservationDate(reservation.creadaUtc)}`;
    card.append(created);
    elements.myReservationsContent.append(card);
  }
}

function formatReservationDate(value) {
  const date = new Date(value.length === 10 ? `${value}T12:00:00` : value);
  return new Intl.DateTimeFormat("es-PE", { dateStyle: "medium" }).format(date);
}

async function loadMyReservations() {
  const sessionUserId = state.authSession?.user?.id;
  if (!sessionUserId) {
    openAuthDialog("signin");
    return;
  }

  const requestId = ++state.myReservationsRequestId;
  appendReservationMessage("Cargando tus solicitudes…");
  if (!elements.myReservationsDialog.open) elements.myReservationsDialog.showModal();

  try {
    const reservations = await requestJson("/api/reservas/propias", { requiresAuth: true });
    if (requestId !== state.myReservationsRequestId ||
        sessionUserId !== state.authSession?.user?.id) {
      return;
    }
    if (!Array.isArray(reservations)) {
      throw new Error("La API devolvió una lista de reservas con formato no válido.");
    }
    renderMyReservations(reservations);
  } catch (error) {
    if (requestId !== state.myReservationsRequestId ||
        sessionUserId !== state.authSession?.user?.id) {
      return;
    }
    elements.myReservationsContent.replaceChildren();
    appendReservationMessage(`No se pudieron cargar tus reservas: ${error.message}`, "my-reservations-error");
    const retry = document.createElement("button");
    retry.type = "button";
    retry.className = "btn btn-outline-brand";
    retry.dataset.openMyReservations = "";
    retry.textContent = "Reintentar";
    elements.myReservationsContent.append(retry);
  }
}

function updateBookingIdentity() {
  const user = state.authSession?.user;
  const nameInput = document.querySelector("#guest-name");
  const emailInput = document.querySelector("#guest-email");
  if (nameInput && user) {
    nameInput.value = user.user_metadata?.full_name || nameInput.value || "";
  }
  if (emailInput && user) {
    emailInput.value = user.email || "";
  }
}

async function initializeAuth() {
  renderAuthAction();
  if (!authClient) return;

  const hashParams = new URLSearchParams(window.location.hash.slice(1));
  const queryParams = new URLSearchParams(window.location.search);
  const recoveryErrorCode = hashParams.get("error_code") || queryParams.get("error_code");

  authClient.auth.onAuthStateChange((event, session) => {
    const previousUserId = state.authSession?.user?.id;
    state.authSession = session;
    if (previousUserId !== session?.user?.id) clearMyReservations();
    renderAuthAction();
    updateBookingIdentity();
    if (event === "PASSWORD_RECOVERY") {
      setAuthMode("recovery-update");
      if (!authDialog.open) authDialog.showModal();
      authPasswordInput.focus();
    }
  });

  const { data, error } = await authClient.auth.getSession();
  if (error) throw new Error(`No se pudo recuperar la sesión: ${error.message}`);
  state.authSession = data.session;
  renderAuthAction();

  if (recoveryErrorCode) {
    window.history.replaceState(null, "", `${window.location.pathname}${window.location.search}`);
    setAuthMode("signin");
    authMessage.textContent = recoveryErrorCode === "otp_expired"
      ? "El enlace de recuperación venció o ya se utilizó. Solicita uno nuevo."
      : "No se pudo validar el enlace. Solicita uno nuevo e inténtalo otra vez.";
    authMessage.classList.remove("d-none");
    if (!authDialog.open) authDialog.showModal();
  }
}

function getRoomOffers(productId) {
  return state.promotions.filter((promotion) =>
    promotion.activa && promotion.productosIds?.includes(productId)
  );
}

function getRoomPrice(product) {
  const offer = getRoomOffers(product.id)
    .sort((first, second) => second.porcentajeDescuento - first.porcentajeDescuento)[0];
  return {
    offer,
    price: offer ? product.precioPorNoche * (1 - offer.porcentajeDescuento / 100) : product.precioPorNoche
  };
}

function renderCategories() {
  if (!elements.category) return;
  elements.category.replaceChildren(new Option("Todas", ""));
  for (const category of state.categories) {
    const option = document.createElement("option");
    option.value = category.id;
    option.textContent = category.nombre;
    elements.category.append(option);
  }
}

function renderProducts() {
  if (!elements.roomGrid) return;
  elements.roomGrid.setAttribute("aria-busy", "false");
  elements.catalogStatus.setAttribute("aria-busy", "false");
  elements.catalogStatus.textContent = state.total === 1
    ? "1 habitación disponible"
    : `${state.total} habitaciones disponibles`;
  elements.apiError.classList.add("d-none");
  elements.emptyState.classList.toggle("d-none", state.total > 0);
  elements.roomGrid.classList.toggle("d-none", state.total === 0);
  elements.pagination.classList.toggle("d-none", state.totalPages < 2);

  if (state.total === 0) {
    elements.roomGrid.replaceChildren();
    return;
  }

  const categoryById = new Map(state.categories.map((category) => [category.id, category.nombre]));
  elements.roomGrid.innerHTML = state.products.map((product, index) => {
    const { offer, price } = getRoomPrice(product);
    const inCart = state.cart.has(product.id);
    const image = safeImageUrl(product.imagenUrl);
    const category = categoryById.get(product.categoriaId) || "Habitación";
    const features = product.caracteristicas.slice(0, 2).map(escapeHtml).join('<span class="feature-separator">·</span>');

    return `
      <article class="room-card" style="--card-order:${index}">
        <button class="room-image-button" type="button" data-detail="${product.id}" aria-label="Ver detalle de ${escapeHtml(product.nombre)}">
          <img class="room-image" src="${escapeHtml(image)}" alt="${escapeHtml(product.nombre)}" loading="lazy" data-room-image>
          <span class="room-category">${escapeHtml(category)}</span>
          ${offer ? `<span class="room-deal">${offer.porcentajeDescuento}% menos</span>` : ""}
          <span class="image-arrow" aria-hidden="true">↗</span>
        </button>
        <div class="room-card-body">
          <div class="room-card-title-row">
            <h3>${escapeHtml(product.nombre)}</h3>
            <span class="room-capacity" aria-label="Capacidad máxima ${product.capacidad} huéspedes">♙ ${product.capacidad}</span>
          </div>
          <p class="room-features">${features}</p>
          <div class="room-card-bottom">
            <div class="room-price">${offer ? `<del>${formatPrice(product.precioPorNoche)}</del>` : ""}
              <strong>${formatPrice(price)}</strong><span>/ noche</span>
            </div>
            <button class="room-add ${inCart ? "is-added" : ""}" type="button" data-cart-toggle="${product.id}" aria-pressed="${inCart}">
              ${inCart ? "Añadida ✓" : "Añadir +"}
            </button>
          </div>
        </div>
      </article>`;
  }).join("");

  for (const image of elements.roomGrid.querySelectorAll("[data-room-image]")) {
    image.addEventListener("error", () => {
      image.src = "./assets/room-placeholder.svg";
    }, { once: true });
  }

  renderPagination();
}

function renderPagination() {
  if (state.totalPages < 2) {
    elements.pagination.replaceChildren();
    return;
  }

  const previousDisabled = state.page <= 1 ? "disabled" : "";
  const nextDisabled = state.page >= state.totalPages ? "disabled" : "";
  elements.pagination.innerHTML = `
    <button class="page-button" type="button" data-page="${state.page - 1}" ${previousDisabled} aria-label="Página anterior">←</button>
    <span>Página <strong>${state.page}</strong> de ${state.totalPages}</span>
    <button class="page-button" type="button" data-page="${state.page + 1}" ${nextDisabled} aria-label="Página siguiente">→</button>`;
}

function renderServices() {
  if (!elements.serviceGrid) return;
  elements.serviceGrid.setAttribute("aria-busy", "false");
  elements.serviceGrid.innerHTML = state.services.map((service) => `
    <article class="service-card">
      <span class="service-icon" aria-hidden="true">${escapeHtml(service.icono)}</span>
      <div>
        <h3>${escapeHtml(service.nombre)}</h3>
        <p>${escapeHtml(service.descripcion)}</p>
        <span class="service-kind">${service.incluido ? "INCLUIDO" : "A SOLICITUD"}</span>
      </div>
    </article>`).join("");
}

function renderPromotions() {
  if (!elements.offerList) {
    renderCart();
    return;
  }
  elements.offerList.setAttribute("aria-busy", "false");
  elements.offerList.innerHTML = state.promotions.map((promotion, index) => `
    <article class="offer-card">
      <div class="offer-number">0${index + 1}</div>
      <div class="offer-copy">
        <span class="offer-label">${promotion.porcentajeDescuento}% DE DESCUENTO</span>
        <h3>${escapeHtml(promotion.nombre)}</h3>
        <p>${escapeHtml(promotion.descripcion)}</p>
      </div>
      <button class="offer-code" type="button" data-copy-code="${escapeHtml(promotion.codigo)}" aria-label="Copiar código ${escapeHtml(promotion.codigo)}">
        <span>CÓDIGO</span><strong>${escapeHtml(promotion.codigo)}</strong><small>Copiar</small>
      </button>
    </article>`).join("");
  if (state.products.length > 0) renderProducts();
  renderCart();
}

function showCatalogError(error) {
  if (!elements.roomGrid) return;
  elements.roomGrid.setAttribute("aria-busy", "false");
  elements.catalogStatus.setAttribute("aria-busy", "false");
  elements.catalogStatus.textContent = "";
  elements.roomGrid.replaceChildren();
  elements.emptyState.classList.add("d-none");
  elements.pagination.classList.add("d-none");
  elements.apiErrorMessage.textContent = error.message;
  elements.apiError.classList.remove("d-none");
}

async function loadProducts() {
  if (!elements.roomGrid) return;
  const requestId = ++state.catalogRequestId;
  elements.roomGrid.setAttribute("aria-busy", "true");
  elements.catalogStatus.setAttribute("aria-busy", "true");
  elements.apiError.classList.add("d-none");
  elements.emptyState.classList.add("d-none");
  elements.catalogStatus.textContent = "Buscando habitaciones…";
  const parameters = new URLSearchParams({
    pagina: String(state.page),
    tamanoPagina: "6"
  });
  const query = elements.search.value.trim();
  if (query) parameters.set("q", query);
  if (elements.category.value) parameters.set("categoriaId", elements.category.value);
  if (elements.guests.value) parameters.set("huespedes", elements.guests.value);
  if (elements.sort.value) parameters.set("orden", elements.sort.value);

  try {
    const result = await requestJson(`/api/productos?${parameters}`);
    if (requestId !== state.catalogRequestId) return;
    state.products = result.items;
    state.total = result.total;
    state.page = result.pagina;
    state.totalPages = result.totalPaginas;
    renderProducts();
  } catch (error) {
    if (requestId !== state.catalogRequestId) return;
    showCatalogError(error);
  }
}

async function loadSupportingResources() {
  const requests = [];
  if (elements.category || elements.roomGrid) {
    requests.push(requestJson("/api/categorias").then((categories) => {
      state.categories = categories;
      if (elements.categoriesError) elements.categoriesError.classList.add("d-none");
      if (elements.category) elements.category.disabled = false;
      renderCategories();
      renderProducts();
    }).catch((error) => {
      if (elements.category) elements.category.disabled = true;
      if (elements.categoriesError) showResourceError(elements.categoriesError, `No se pudieron cargar las categorías: ${error.message}`);
    }));
  }
  if (elements.serviceGrid) {
    requests.push(requestJson("/api/servicios").then((services) => {
      state.services = services;
      renderServices();
    }).catch((error) => {
      if (elements.servicesError) showResourceError(elements.servicesError, `No se pudieron cargar los servicios: ${error.message}`);
    }));
  }
  requests.push(requestJson("/api/promociones").then((promotions) => {
      state.promotions = promotions;
      renderPromotions();
    }).catch((error) => {
      if (elements.offersError) showResourceError(elements.offersError, `No se pudieron cargar las promociones: ${error.message}`);
    }));

  await Promise.all(requests);
}

function showResourceError(element, message) {
  element.textContent = message;
  element.classList.remove("d-none");
}

function showToast(message) {
  elements.toast.textContent = message;
  elements.toast.classList.add("is-visible");
  window.clearTimeout(state.toastTimer);
  state.toastTimer = window.setTimeout(() => elements.toast.classList.remove("is-visible"), 2800);
}

function renderCart() {
  if (!elements.cartContent) return;
  const rooms = [...state.cart.values()];
  const count = document.querySelector("[data-cart-count]");
  if (count) count.textContent = String(rooms.length);
  elements.cartSummary.classList.toggle("d-none", rooms.length === 0);

  if (rooms.length === 0) {
    elements.cartContent.innerHTML = `
      <div class="cart-empty">
        <span aria-hidden="true">⌑</span>
        <h3>Tu selección está esperando.</h3>
        <p>Añade una habitación para planear tu próxima estadía en Huancayo.</p>
        <button class="text-link" type="button" data-close-cart>Explorar habitaciones <span aria-hidden="true">↗</span></button>
      </div>`;
    return;
  }

  elements.cartContent.innerHTML = rooms.map(({ product }) => {
    const { offer, price } = getRoomPrice(product);
    return `
      <article class="cart-room">
        <img src="${escapeHtml(safeImageUrl(product.imagenUrl))}" alt="" data-cart-image>
        <div class="cart-room-copy"><span>${formatPrice(price)} / noche</span><h3>${escapeHtml(product.nombre)}</h3>
          ${offer ? `<small>${offer.porcentajeDescuento}% de descuento aplicado</small>` : ""}
          <button class="cart-remove" type="button" data-remove-room="${product.id}">Quitar</button>
        </div>
      </article>`;
  }).join("");

  for (const image of elements.cartContent.querySelectorAll("[data-cart-image]")) {
    image.addEventListener("error", () => {
      image.src = "./assets/room-placeholder.svg";
    }, { once: true });
  }

  const estimatePerNight = rooms.reduce((total, { product }) => total + getRoomPrice(product).price, 0);
  elements.cartTotal.textContent = formatPrice(estimatePerNight);
}

function restoreCart() {
  try {
    const savedCart = sessionStorage.getItem("hotel-incontrastable-cart");
    if (!savedCart) return;
    const rooms = JSON.parse(savedCart);
    if (!Array.isArray(rooms)) throw new TypeError("El formato guardado no es una lista.");
    for (const item of rooms) {
      const product = item?.product;
      if (Number.isInteger(product?.id) && product.id > 0 && typeof product.nombre === "string") {
        state.cart.set(product.id, { product });
      }
    }
  } catch (error) {
    showToast(`No se pudo recuperar la selección guardada: ${error.message}`);
  }
}

function persistCart() {
  try {
    sessionStorage.setItem("hotel-incontrastable-cart", JSON.stringify([...state.cart.values()]));
  } catch (error) {
    showToast(`No se pudo guardar la selección en esta pestaña: ${error.message}`);
  }
}

function openCart() {
  if (!elements.cartDrawer || !elements.cartBackdrop) return;
  elements.cartBackdrop.hidden = false;
  requestAnimationFrame(() => {
    elements.cartBackdrop.classList.add("is-visible");
    elements.cartDrawer.classList.add("is-open");
    elements.cartDrawer.setAttribute("aria-hidden", "false");
  });
  document.body.classList.add("drawer-open");
  elements.cartDrawer.querySelector("[data-close-cart]").focus();
}

function closeCart() {
  if (!elements.cartDrawer || !elements.cartBackdrop) return;
  elements.cartBackdrop.classList.remove("is-visible");
  elements.cartDrawer.classList.remove("is-open");
  elements.cartDrawer.setAttribute("aria-hidden", "true");
  document.body.classList.remove("drawer-open");
  window.setTimeout(() => {
    if (!elements.cartDrawer.classList.contains("is-open")) elements.cartBackdrop.hidden = true;
  }, 250);
}

function showDetail(product) {
  if (!elements.detailContent || !elements.detailDialog) return;
  state.details.set(product.id, product);
  const category = state.categories.find((item) => item.id === product.categoriaId)?.nombre || "Habitación";
  const { offer, price } = getRoomPrice(product);
  elements.detailContent.innerHTML = `
    <div class="detail-image-wrap">
      <img class="detail-image" src="${escapeHtml(safeImageUrl(product.imagenUrl))}" alt="${escapeHtml(product.nombre)}">
      <span class="room-category">${escapeHtml(category)}</span>
    </div>
    <div class="detail-copy">
      <p class="eyebrow">${escapeHtml(category)} · HASTA ${product.capacidad} HUÉSPEDES</p>
      <h2 id="detail-title">${escapeHtml(product.nombre)}</h2>
      <p>${escapeHtml(product.descripcion)}</p>
      <div class="detail-meta"><span>♙ ${product.capacidad} huéspedes</span><span>▱ ${product.metrosCuadrados} m²</span><span>⌂ ${escapeHtml(product.tipoCama)}</span></div>
      <ul class="detail-features">${product.caracteristicas.map((feature) => `<li>${escapeHtml(feature)}</li>`).join("")}</ul>
      ${offer ? `<div class="detail-promo">${offer.porcentajeDescuento}% de descuento · ${escapeHtml(offer.nombre)}</div>` : ""}
      <div class="detail-price"><span>Desde</span>${offer ? `<del>${formatPrice(product.precioPorNoche)}</del>` : ""}<strong>${formatPrice(price)}</strong><span>por noche</span></div>
      <button class="btn btn-primary-brand w-100" type="button" data-detail-add="${product.id}">Añadir a mi selección <span aria-hidden="true">↗</span></button>
    </div>`;
  elements.detailDialog.showModal();
}

async function loadDetail(productId) {
  try {
    const product = await requestJson(`/api/productos/${productId}`);
    state.details.set(product.id, product);
    showDetail(product);
  } catch (error) {
    showToast(error.message);
  }
}

function addRoomToCart(productId) {
  if (state.cart.has(productId)) {
    showToast("Esa habitación ya está en tu selección.");
    return;
  }

  const product = state.products.find((item) => item.id === productId) ||
    state.details.get(productId) ||
    [...state.cart.values()].map(({ product: item }) => item).find((item) => item.id === productId);
  if (!product) {
    showToast("No pudimos encontrar esa habitación. Recarga el catálogo e inténtalo nuevamente.");
    return;
  }

  state.cart.set(productId, { product });
  persistCart();
  renderCart();
  renderProducts();
  showToast("Habitación añadida a tu selección.");
}

function removeRoomFromCart(productId) {
  state.cart.delete(productId);
  persistCart();
  renderCart();
  renderProducts();
}

function getDateInputValue(date) {
  const year = date.getFullYear();
  const month = String(date.getMonth() + 1).padStart(2, "0");
  const day = String(date.getDate()).padStart(2, "0");
  return `${year}-${month}-${day}`;
}

function addDaysToDate(value, days) {
  const [year, month, day] = value.split("-").map(Number);
  const date = new Date(year, month - 1, day);
  date.setDate(date.getDate() + days);
  return getDateInputValue(date);
}

function getStayNights(checkIn, checkOut) {
  const [inYear, inMonth, inDay] = checkIn.split("-").map(Number);
  const [outYear, outMonth, outDay] = checkOut.split("-").map(Number);
  const arrival = Date.UTC(inYear, inMonth - 1, inDay);
  const departure = Date.UTC(outYear, outMonth - 1, outDay);
  return Math.round((departure - arrival) / 86_400_000);
}

function prepareBookingForm() {
  if (!state.authSession) {
    state.pendingBookingStart = true;
    closeCart();
    openAuthDialog("signin");
    return;
  }

  const rooms = [...state.cart.values()];
  const maxGuests = rooms.reduce((sum, { product }) => sum + product.capacidad, 0);
  elements.bookingGuests.replaceChildren();

  for (let guests = 1; guests <= maxGuests; guests += 1) {
    const option = document.createElement("option");
    option.value = String(guests);
    option.textContent = `${guests} ${guests === 1 ? "huésped" : "huéspedes"}`;
    elements.bookingGuests.append(option);
  }

  elements.bookingGuests.value = String(Math.min(2, maxGuests));
  elements.bookingError.classList.add("d-none");
  elements.bookingConfirmation.classList.add("d-none");
  elements.bookingForm.classList.remove("d-none");

  const tomorrow = new Date();
  tomorrow.setDate(tomorrow.getDate() + 1);
  const arrival = getDateInputValue(tomorrow);
  elements.checkIn.min = getDateInputValue(new Date());
  elements.checkIn.value = arrival;
  elements.checkOut.min = addDaysToDate(arrival, 1);
  elements.checkOut.value = addDaysToDate(arrival, 2);
  updateBookingIdentity();
  updateBookingEstimate();
  closeCart();
  elements.bookingDialog.showModal();
}

function updateBookingEstimate() {
  const checkIn = elements.checkIn.value;
  const checkOut = elements.checkOut.value;
  if (!checkIn || !checkOut) {
    elements.bookingCost.textContent = "Elige fechas de llegada y salida.";
    return;
  }
  const nights = getStayNights(checkIn, checkOut);
  const nightlyTotal = [...state.cart.values()].reduce(
    (total, { product }) => total + getRoomPrice(product).price,
    0
  );
  elements.bookingCost.textContent = nights > 0
    ? `Estimado: ${formatPrice(nightlyTotal * nights)} por ${nights} ${nights === 1 ? "noche" : "noches"} · no se realizará ningún cobro.`
    : "Elige una fecha de salida posterior a la llegada.";
}

async function submitBooking(event) {
  event.preventDefault();
  elements.bookingError.classList.add("d-none");
  const checkIn = elements.checkIn.value;
  const checkOut = elements.checkOut.value;
  const guests = Number(elements.bookingGuests.value);
  const name = document.querySelector("#guest-name").value.trim();
  const email = document.querySelector("#guest-email").value.trim();
  const rooms = [...state.cart.values()];
  const maxGuests = rooms.reduce((sum, { product }) => sum + product.capacidad, 0);

  if (rooms.length === 0) {
    showBookingError("Añade al menos una habitación antes de simular la reserva.");
    return;
  }
  if (!state.authSession) {
    showBookingError("Inicia sesión antes de registrar una reserva.");
    openAuthDialog("signin");
    return;
  }
  if (!checkIn || !checkOut || getStayNights(checkIn, checkOut) < 1) {
    showBookingError("La salida debe ser posterior a la fecha de llegada.");
    return;
  }
  if (guests < 1 || guests > maxGuests) {
    showBookingError(`La selección admite hasta ${maxGuests} huéspedes.`);
    return;
  }
  if (!name || !document.querySelector("#guest-email").checkValidity()) {
    showBookingError("Ingresa un nombre y un correo electrónico válido para continuar.");
    return;
  }

  const arrivalLabel = new Intl.DateTimeFormat("es-PE", { dateStyle: "medium" }).format(new Date(`${checkIn}T12:00:00`));
  const departureLabel = new Intl.DateTimeFormat("es-PE", { dateStyle: "medium" }).format(new Date(`${checkOut}T12:00:00`));
  const roomNames = rooms.map(({ product }) => product.nombre).join(", ");

  const submitButton = elements.bookingForm.querySelector('[type="submit"]');
  submitButton.disabled = true;
  try {
    const reservation = await requestJson("/api/reservas", {
      requiresAuth: true,
      method: "POST",
      body: JSON.stringify({
        nombreContacto: name,
        correo: email,
        productosIds: rooms.map(({ product }) => product.id),
        fechaEntrada: checkIn,
        fechaSalida: checkOut,
        huespedes: guests
      })
    });

    elements.bookingForm.classList.add("d-none");
    elements.bookingConfirmation.innerHTML = `
      <span class="confirmation-icon" aria-hidden="true">✓</span>
      <p class="eyebrow">SOLICITUD REGISTRADA</p>
      <h3>¡Gracias, ${escapeHtml(name)}!</h3>
      <p>Registramos tu solicitud para <strong>${escapeHtml(roomNames)}</strong>.</p>
      <div class="confirmation-details"><span>Fechas</span><strong>${escapeHtml(arrivalLabel)} — ${escapeHtml(departureLabel)}</strong><span>Huéspedes</span><strong>${guests}</strong><span>Estimado</span><strong>${formatPrice(reservation.totalEstimado)}</strong></div>
      <p class="confirmation-code">Código de solicitud <strong>${escapeHtml(reservation.codigo)}</strong></p>
      <p class="confirmation-note">Solicitud de demostración guardada en la base de datos y vinculada a tu cuenta. No confirma disponibilidad ni procesa pagos.</p>
      <button class="btn btn-primary-brand w-100" type="button" data-close-booking>Entendido</button>`;
    elements.bookingConfirmation.classList.remove("d-none");
    state.cart.clear();
    persistCart();
    renderCart();
    renderProducts();
  } catch (error) {
    showBookingError(error.message);
  } finally {
    submitButton.disabled = false;
  }
}

async function submitAuth(event) {
  event.preventDefault();
  if (!authForm.reportValidity()) return;
  authMessage.classList.add("d-none");
  if (!authClient) {
    openAuthDialog(state.authMode);
    return;
  }

  const formData = new FormData(authForm);
  const email = String(formData.get("email") || "").trim();
  const password = String(formData.get("password") || "");
  const passwordConfirm = String(formData.get("passwordConfirm") || "");
  if (state.authMode === "recovery-update" && password !== passwordConfirm) {
    authMessage.textContent = "Las contraseñas no coinciden.";
    authMessage.classList.remove("d-none");
    return;
  }

  const submitButton = document.querySelector("#auth-submit");
  submitButton.disabled = true;

  try {
    if (state.authMode === "recovery-request") {
      const { error } = await authClient.auth.resetPasswordForEmail(email, {
        redirectTo: window.location.origin
      });
      if (error) throw new Error(error.message);
      authMessage.textContent = "Si existe una cuenta con ese correo, recibirás un enlace para restablecer la contraseña.";
      authMessage.classList.remove("d-none");
      return;
    }

    if (state.authMode === "recovery-update") {
      const { error } = await authClient.auth.updateUser({ password });
      if (error) throw new Error(error.message);
      authDialog.close();
      authForm.reset();
      setAuthMode("signin");
      showToast("Contraseña actualizada correctamente.");
      return;
    }

    const result = state.authMode === "signup"
      ? await authClient.auth.signUp({
        email,
        password,
        options: {
          data: { full_name: String(formData.get("name") || "").trim() },
          emailRedirectTo: `${window.location.origin}/habitaciones.html`
        }
      })
      : await authClient.auth.signInWithPassword({ email, password });

    if (result.error) throw new Error(result.error.message);
    if (result.data.session) {
      state.authSession = result.data.session;
      renderAuthAction();
      updateBookingIdentity();
      authDialog.close();
      if (state.authAudience === "admin") {
        state.pendingBookingStart = false;
        window.location.assign("./admin.html");
        return;
      }
      if (state.pendingBookingStart) {
        state.pendingBookingStart = false;
        prepareBookingForm();
      }
      return;
    }

    state.pendingBookingStart = false;
    authMessage.textContent = "Cuenta creada. Revisa tu correo y confirma la dirección para iniciar sesión.";
    authMessage.classList.remove("d-none");
  } catch (error) {
    authMessage.textContent = error.message || "No se pudo completar el acceso.";
    authMessage.classList.remove("d-none");
  } finally {
    submitButton.disabled = false;
  }
}

function showBookingError(message) {
  elements.bookingError.textContent = message;
  elements.bookingError.classList.remove("d-none");
}

function clearFilters() {
  elements.filters.reset();
  state.page = 1;
  loadProducts();
}

document.addEventListener("click", async (event) => {
  if (event.target.matches("[data-auth-action]")) {
    if (!state.authSession) {
      openAuthDialog("signin");
    } else if (authClient) {
      const { error } = await authClient.auth.signOut();
      if (error) showToast(`No se pudo cerrar la sesión: ${error.message}`);
      else {
        state.authSession = null;
        clearMyReservations();
        renderAuthAction();
        showToast("Sesión cerrada.");
      }
    }
    return;
  }

  if (event.target.matches("#auth-mode-toggle")) {
    setAuthMode(state.authMode === "signin" ? "signup" : "signin");
    return;
  }

  if (event.target.matches("#auth-forgot-password")) {
    setAuthMode("recovery-request");
    return;
  }

  if (event.target.closest("[data-open-my-reservations]")) {
    await loadMyReservations();
    return;
  }

  const audienceButton = event.target.closest("[data-auth-audience]");
  if (audienceButton) {
    setAuthAudience(audienceButton.dataset.authAudience);
    return;
  }

  const detailButton = event.target.closest("[data-detail]");
  if (detailButton) {
    await loadDetail(Number(detailButton.dataset.detail));
    return;
  }

  const addButton = event.target.closest("[data-cart-toggle]");
  if (addButton) {
    const productId = Number(addButton.dataset.cartToggle);
    if (state.cart.has(productId)) {
      removeRoomFromCart(productId);
    } else {
      addRoomToCart(productId);
    }
    return;
  }

  const detailAddButton = event.target.closest("[data-detail-add]");
  if (detailAddButton) {
    addRoomToCart(Number(detailAddButton.dataset.detailAdd));
    elements.detailDialog.close();
    return;
  }

  const removeButton = event.target.closest("[data-remove-room]");
  if (removeButton) {
    removeRoomFromCart(Number(removeButton.dataset.removeRoom));
    return;
  }

  const pageButton = event.target.closest("[data-page]");
  if (pageButton && !pageButton.disabled) {
    state.page = Number(pageButton.dataset.page);
    await loadProducts();
    document.querySelector("#habitaciones").scrollIntoView({ behavior: "smooth" });
    return;
  }

  const copyButton = event.target.closest("[data-copy-code]");
  if (copyButton) {
    try {
      await navigator.clipboard.writeText(copyButton.dataset.copyCode);
      showToast(`Código ${copyButton.dataset.copyCode} copiado.`);
    } catch (error) {
      if (error instanceof DOMException && error.name === "NotAllowedError") {
        showToast(`Usa el código ${copyButton.dataset.copyCode} en tu simulación.`);
      } else {
        throw error;
      }
    }
    return;
  }

  if (event.target.matches("[data-open-cart]")) openCart();
  if (event.target.closest("[data-close-cart]")) closeCart();
  if (event.target.matches("#drawer-backdrop")) closeCart();
  if (event.target.closest("[data-close-detail]")) elements.detailDialog.close();
  if (event.target.closest("[data-close-booking]")) elements.bookingDialog.close();
  if (event.target.closest("[data-close-auth]")) authDialog.close();
  if (event.target.closest("[data-close-my-reservations]")) elements.myReservationsDialog.close();
  if (event.target.matches("#start-booking")) prepareBookingForm();

  if (event.target.closest(".nav-link")) closeMobileNavigation();
});

function closeMobileNavigation() {
  const navigation = document.querySelector("#site-nav");
  const toggle = document.querySelector(".navbar-toggler");
  if (!navigation || !toggle) return;
  navigation.classList.remove("show");
  toggle.setAttribute("aria-expanded", "false");
}

const navigation = document.querySelector("#site-nav");
const navigationToggle = document.querySelector(".navbar-toggler");
navigationToggle?.addEventListener("click", () => {
  const isExpanded = navigationToggle.getAttribute("aria-expanded") === "true";
  navigationToggle.setAttribute("aria-expanded", String(!isExpanded));
  navigation?.classList.toggle("show", !isExpanded);
});

if (elements.filters) {
elements.filters.addEventListener("submit", (event) => {
  event.preventDefault();
  state.page = 1;
  loadProducts();
});
}

if (elements.search) {
elements.search.addEventListener("input", () => {
  window.clearTimeout(state.searchTimer);
  state.searchTimer = window.setTimeout(() => {
    state.page = 1;
    loadProducts();
  }, 300);
});
}

for (const filter of [elements.category, elements.guests, elements.sort]) {
filter?.addEventListener("change", () => {
  state.page = 1;
  loadProducts();
});
}

document.querySelector("#clear-filters")?.addEventListener("click", clearFilters);
document.querySelector("#retry-api")?.addEventListener("click", loadProducts);
authForm.addEventListener("submit", submitAuth);
elements.bookingForm?.addEventListener("submit", submitBooking);
elements.checkIn?.addEventListener("change", () => {
if (!elements.checkIn.value) {
  updateBookingEstimate();
  return;
  }
  const minimumDeparture = addDaysToDate(elements.checkIn.value, 1);
  elements.checkOut.min = minimumDeparture;
  if (elements.checkOut.value < minimumDeparture) elements.checkOut.value = minimumDeparture;
  updateBookingEstimate();
});
elements.checkOut?.addEventListener("change", updateBookingEstimate);
elements.bookingGuests?.addEventListener("change", updateBookingEstimate);

document.addEventListener("keydown", (event) => {
  if (event.key === "Escape") closeCart();
});

function initializeRoomRoulette() {
  const roulette = document.querySelector("[data-room-roulette]");
  if (!roulette) return;

  const slides = [...roulette.querySelectorAll("[data-roulette-slide]")];
  const dots = [...roulette.querySelectorAll("[data-roulette-dot]")];
  const current = roulette.querySelector("[data-roulette-current]");
  const previousButton = roulette.querySelector("[data-roulette-prev]");
  const nextButton = roulette.querySelector("[data-roulette-next]");
  let activeIndex = 0;
  let rotationTimer;

  function showSlide(index) {
    activeIndex = (index + slides.length) % slides.length;
    slides.forEach((slide, slideIndex) => {
      const isActive = slideIndex === activeIndex;
      slide.classList.toggle("is-active", isActive);
      slide.setAttribute("aria-hidden", String(!isActive));
    });
    dots.forEach((dot, dotIndex) => {
      const isActive = dotIndex === activeIndex;
      dot.classList.toggle("is-active", isActive);
      dot.setAttribute("aria-selected", String(isActive));
    });
    if (current) current.textContent = String(activeIndex + 1).padStart(2, "0");
  }

  function startRotation() {
    window.clearInterval(rotationTimer);
    rotationTimer = window.setInterval(() => showSlide(activeIndex + 1), 5000);
  }

  function selectSlide(index) {
    showSlide(index);
    startRotation();
  }

  previousButton?.addEventListener("click", () => selectSlide(activeIndex - 1));
  nextButton?.addEventListener("click", () => selectSlide(activeIndex + 1));
  dots.forEach((dot, index) => dot.addEventListener("click", () => selectSlide(index)));
  roulette.addEventListener("mouseenter", () => window.clearInterval(rotationTimer));
  roulette.addEventListener("mouseleave", startRotation);
  roulette.addEventListener("focusin", () => window.clearInterval(rotationTimer));
  roulette.addEventListener("focusout", (event) => {
    if (!roulette.contains(event.relatedTarget)) startRotation();
  });
  roulette.addEventListener("keydown", (event) => {
    if (event.key === "ArrowLeft") {
      event.preventDefault();
      selectSlide(activeIndex - 1);
    }
    if (event.key === "ArrowRight") {
      event.preventDefault();
      selectSlide(activeIndex + 1);
    }
  });

  showSlide(0);
  if (!window.matchMedia("(prefers-reduced-motion: reduce)").matches) startRotation();
}

async function startApplication() {
  restoreCart();
  renderCart();
  initializeRoomRoulette();
  await initializeAuth();
  const requests = [loadSupportingResources()];
  if (elements.roomGrid) requests.push(loadProducts());
  await Promise.all(requests);
}

startApplication();

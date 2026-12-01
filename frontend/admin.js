const config = window.HOTEL_CONFIG || {};
const apiBaseUrl = typeof config.apiBaseUrl === "string" ? config.apiBaseUrl.replace(/\/+$/, "") : "";
const adminClient = typeof window.supabase?.createClient === "function" &&
  typeof config.supabaseUrl === "string" &&
  typeof config.supabasePublishableKey === "string" &&
  config.supabaseUrl &&
  config.supabasePublishableKey
  ? window.supabase.createClient(config.supabaseUrl, config.supabasePublishableKey)
  : null;

const state = {
  session: null,
  rooms: [],
  reservations: [],
  busy: false
};

const elements = {
  loginPanel: document.querySelector("#admin-login-panel"),
  loginForm: document.querySelector("#admin-login-form"),
  loginMessage: document.querySelector("#admin-login-message"),
  loginSubmit: document.querySelector("#admin-login-submit"),
  forgotPassword: document.querySelector("#admin-forgot-password"),
  accessMessage: document.querySelector("#admin-access-message"),
  globalMessage: document.querySelector("#admin-global-message"),
  dashboard: document.querySelector("#admin-dashboard"),
  sessionLabel: document.querySelector("#admin-session-label"),
  userName: document.querySelector("#admin-user-name"),
  signOut: document.querySelector("#admin-signout"),
  refresh: document.querySelector("#admin-refresh"),
  roomForm: document.querySelector("#room-form"),
  roomId: document.querySelector("#room-id"),
  roomSave: document.querySelector("#room-save"),
  roomCancel: document.querySelector("#room-cancel"),
  roomsTable: document.querySelector("#rooms-table"),
  roomsEmpty: document.querySelector("#rooms-empty"),
  reservationForm: document.querySelector("#reservation-form"),
  reservationCancel: document.querySelector("#reservation-cancel"),
  reservationsTable: document.querySelector("#reservations-table"),
  reservationsEmpty: document.querySelector("#reservations-empty")
};

function showMessage(element, message) {
  element.textContent = message;
  element.classList.remove("d-none");
}

function hideMessage(element) {
  element.textContent = "";
  element.classList.add("d-none");
}

function displayError(error, element = elements.globalMessage) {
  const message = error instanceof Error ? error.message : "Ocurrió un error inesperado.";
  showMessage(element, message);
}

async function requestApi(route, options = {}) {
  if (!adminClient) {
    throw new Error("Falta configurar Supabase Auth en frontend/config.js.");
  }

  const { data, error: sessionError } = await adminClient.auth.getSession();
  if (sessionError) throw new Error(sessionError.message);
  if (!data.session) throw new Error("Inicia sesión para continuar.");

  const headers = {
    Accept: "application/json",
    Authorization: `Bearer ${data.session.access_token}`,
    ...(options.body ? { "Content-Type": "application/json" } : {})
  };
  const response = await fetch(`${apiBaseUrl}${route}`, { ...options, headers });
  if (response.status === 204) return null;

  const responseText = await response.text();
  let responseBody = null;
  if (responseText) {
    try {
      responseBody = JSON.parse(responseText);
    } catch (error) {
      if (!(error instanceof SyntaxError)) throw error;
      responseBody = { error: responseText };
    }
  }

  if (!response.ok) {
    const message = responseBody?.detail || responseBody?.error ||
      responseBody?.title || `La solicitud falló (HTTP ${response.status}).`;
    const apiError = new Error(message);
    apiError.status = response.status;
    throw apiError;
  }

  return responseBody;
}

function setSession(session) {
  state.session = session;
  const user = session?.user;
  const displayName = String(user?.user_metadata?.full_name || "").trim() || user?.email || "Sesión iniciada";
  elements.userName.textContent = user ? `Hola, ${displayName}` : "";
  elements.userName.classList.toggle("d-none", !user);
  elements.userName.title = user?.email || "";
  elements.sessionLabel.textContent = session ? `Sesión: ${session.user.email}` : "";
  elements.signOut.classList.toggle("d-none", !session);
  elements.loginPanel.hidden = Boolean(session);
  elements.dashboard.hidden = true;
  hideMessage(elements.accessMessage);
  hideMessage(elements.globalMessage);
}

function setBusy(isBusy) {
  state.busy = isBusy;
  elements.refresh.disabled = isBusy;
  elements.roomSave.disabled = isBusy;
  elements.loginSubmit.disabled = isBusy;
}

function makeCell(value) {
  const td = document.createElement("td");
  td.textContent = String(value ?? "");
  return td;
}

function makeAction(label, action, id) {
  const button = document.createElement("button");
  button.type = "button";
  button.className = "btn btn-outline-brand btn-sm";
  button.textContent = label;
  button.dataset.action = action;
  button.dataset.id = String(id);
  return button;
}

function formatPrice(value) {
  return new Intl.NumberFormat("es-PE", {
    style: "currency",
    currency: "PEN",
    maximumFractionDigits: 2
  }).format(value);
}

function formatDate(value) {
  return new Intl.DateTimeFormat("es-PE", { dateStyle: "medium" })
    .format(new Date(`${value}T12:00:00`));
}

function renderRooms() {
  elements.roomsTable.replaceChildren();
  elements.roomsEmpty.classList.toggle("d-none", state.rooms.length > 0);

  for (const room of state.rooms) {
    const row = document.createElement("tr");
    row.append(makeCell(room.id));
    const nameCell = makeCell(room.nombre);
    const detail = document.createElement("small");
    detail.textContent = `${room.tipoCama} · ${room.caracteristicas.join(", ")}`;
    nameCell.append(detail);
    row.append(nameCell, makeCell(formatPrice(room.precioPorNoche)), makeCell(`${room.capacidad} huéspedes`));
    const actions = document.createElement("td");
    actions.className = "admin-actions-cell";
    actions.append(
      makeAction("Editar", "edit-room", room.id),
      makeAction("Eliminar", "delete-room", room.id)
    );
    row.append(actions);
    elements.roomsTable.append(row);
  }
}

function renderReservations() {
  elements.reservationsTable.replaceChildren();
  elements.reservationsEmpty.classList.toggle("d-none", state.reservations.length > 0);

  for (const reservation of state.reservations) {
    const row = document.createElement("tr");
    row.append(makeCell(reservation.codigo));
    const contact = makeCell(reservation.nombreContacto);
    const email = document.createElement("small");
    email.textContent = reservation.correo;
    contact.append(email);
    row.append(contact);
    row.append(makeCell(`${formatDate(reservation.fechaEntrada)} – ${formatDate(reservation.fechaSalida)}`));
    row.append(makeCell(reservation.huespedes));
    row.append(makeCell(formatPrice(reservation.totalEstimado)));
    const actions = document.createElement("td");
    actions.className = "admin-actions-cell";
    actions.append(
      makeAction("Editar", "edit-reservation", reservation.id),
      makeAction("Eliminar", "delete-reservation", reservation.id)
    );
    row.append(actions);
    elements.reservationsTable.append(row);
  }
}

async function loadRooms() {
  const firstPage = await requestApi("/api/productos?pagina=1&tamanoPagina=24");
  const rooms = [...firstPage.items];
  for (let page = 2; page <= firstPage.totalPaginas; page += 1) {
    const result = await requestApi(`/api/productos?pagina=${page}&tamanoPagina=24`);
    rooms.push(...result.items);
  }
  state.rooms = rooms;
  renderRooms();
}

async function loadAdminData() {
  hideMessage(elements.globalMessage);
  setBusy(true);
  try {
    const [reservations] = await Promise.all([
      requestApi("/api/reservas"),
      loadRooms()
    ]);
    state.reservations = reservations;
    renderReservations();
    elements.dashboard.hidden = false;
  } catch (error) {
    elements.dashboard.hidden = true;
    if (error?.status === 403) {
      elements.loginPanel.hidden = false;
      showMessage(elements.accessMessage, "La cuenta inició sesión, pero no tiene el rol administrador. Solicita que se asigne admin en public.user_roles.");
    } else {
      displayError(error);
    }
  } finally {
    setBusy(false);
  }
}

function clearRoomForm() {
  elements.roomForm.reset();
  elements.roomId.value = "";
  elements.roomSave.textContent = "Crear habitación";
  elements.roomCancel.classList.add("d-none");
}

function editRoom(room) {
  elements.roomId.value = String(room.id);
  elements.roomForm.elements.nombre.value = room.nombre;
  elements.roomForm.elements.descripcion.value = room.descripcion;
  elements.roomForm.elements.precioPorNoche.value = String(room.precioPorNoche);
  elements.roomForm.elements.capacidad.value = String(room.capacidad);
  elements.roomForm.elements.metrosCuadrados.value = String(room.metrosCuadrados);
  elements.roomForm.elements.tipoCama.value = room.tipoCama;
  elements.roomForm.elements.categoriaId.value = String(room.categoriaId);
  elements.roomForm.elements.caracteristicas.value = room.caracteristicas.join(", ");
  elements.roomForm.elements.imagenUrl.value = room.imagenUrl;
  elements.roomForm.elements.destacado.checked = room.destacado;
  elements.roomSave.textContent = "Guardar habitación";
  elements.roomCancel.classList.remove("d-none");
  document.querySelector("#room-name").focus();
}

function roomRequestFromForm() {
  const form = elements.roomForm.elements;
  return {
    nombre: form.nombre.value.trim(),
    descripcion: form.descripcion.value.trim(),
    precioPorNoche: Number(form.precioPorNoche.value),
    capacidad: Number(form.capacidad.value),
    metrosCuadrados: Number(form.metrosCuadrados.value),
    tipoCama: form.tipoCama.value.trim(),
    categoriaId: Number(form.categoriaId.value),
    caracteristicas: form.caracteristicas.value.split(",").map(value => value.trim()).filter(Boolean),
    imagenUrl: form.imagenUrl.value.trim(),
    destacado: form.destacado.checked
  };
}

function editReservation(reservation) {
  elements.reservationForm.elements.id.value = String(reservation.id);
  elements.reservationForm.elements.nombreContacto.value = reservation.nombreContacto;
  elements.reservationForm.elements.correo.value = reservation.correo;
  elements.reservationForm.elements.fechaEntrada.value = reservation.fechaEntrada;
  elements.reservationForm.elements.fechaSalida.value = reservation.fechaSalida;
  elements.reservationForm.elements.huespedes.value = String(reservation.huespedes);
  elements.reservationForm.elements.productosIds.value = reservation.productosIds.join(", ");
  elements.reservationForm.classList.remove("d-none");
  document.querySelector("#reservation-name").focus();
}

function reservationRequestFromForm() {
  const form = elements.reservationForm.elements;
  const rawIds = form.productosIds.value.split(",").map(value => value.trim()).filter(Boolean);
  if (rawIds.some(value => !/^\d+$/.test(value))) {
    throw new Error("Los IDs de habitación deben ser números enteros separados por comas.");
  }

  return {
    nombreContacto: form.nombreContacto.value.trim(),
    correo: form.correo.value.trim(),
    fechaEntrada: form.fechaEntrada.value,
    fechaSalida: form.fechaSalida.value,
    huespedes: Number(form.huespedes.value),
    productosIds: rawIds.map(Number)
  };
}

elements.loginForm.addEventListener("submit", async event => {
  event.preventDefault();
  hideMessage(elements.loginMessage);
  if (!adminClient) {
    showMessage(elements.loginMessage, "Configura SUPABASE_URL y SUPABASE_PUBLISHABLE_KEY en frontend/config.js.");
    return;
  }

  const formData = new FormData(elements.loginForm);
  elements.loginSubmit.disabled = true;
  try {
    const { error } = await adminClient.auth.signInWithPassword({
      email: String(formData.get("email") || "").trim(),
      password: String(formData.get("password") || "")
    });
    if (error) throw new Error(error.message);
  } catch (error) {
    displayError(error, elements.loginMessage);
  } finally {
    elements.loginSubmit.disabled = false;
  }
});

elements.forgotPassword.addEventListener("click", async () => {
  hideMessage(elements.loginMessage);
  if (!adminClient) {
    showMessage(elements.loginMessage, "Configura SUPABASE_URL y SUPABASE_PUBLISHABLE_KEY en frontend/config.js.");
    return;
  }

  const emailInput = elements.loginForm.elements.email;
  if (!emailInput.reportValidity()) return;

  elements.forgotPassword.disabled = true;
  try {
    const { error } = await adminClient.auth.resetPasswordForEmail(emailInput.value.trim(), {
      redirectTo: window.location.origin
    });
    if (error) throw new Error(error.message);
    showMessage(elements.loginMessage, "Si existe una cuenta con ese correo, recibirás un enlace para restablecer la contraseña.");
  } catch (error) {
    displayError(error, elements.loginMessage);
  } finally {
    elements.forgotPassword.disabled = false;
  }
});

elements.signOut.addEventListener("click", async () => {
  if (!adminClient) return;
  const { error } = await adminClient.auth.signOut();
  if (error) displayError(error);
});

elements.refresh.addEventListener("click", () => loadAdminData());

elements.roomForm.addEventListener("submit", async event => {
  event.preventDefault();
  hideMessage(elements.globalMessage);
  if (!elements.roomForm.reportValidity()) return;

  const roomId = elements.roomId.value;
  const route = roomId ? `/api/productos/${roomId}` : "/api/productos";
  const method = roomId ? "PUT" : "POST";
  setBusy(true);
  try {
    await requestApi(route, { method, body: JSON.stringify(roomRequestFromForm()) });
    clearRoomForm();
    await loadAdminData();
  } catch (error) {
    displayError(error);
  } finally {
    setBusy(false);
  }
});

elements.roomCancel.addEventListener("click", clearRoomForm);

elements.roomsTable.addEventListener("click", async event => {
  const button = event.target.closest("button[data-action]");
  if (!button) return;
  const room = state.rooms.find(item => item.id === Number(button.dataset.id));
  if (!room) return;

  if (button.dataset.action === "edit-room") {
    editRoom(room);
    return;
  }
  if (button.dataset.action !== "delete-room" ||
      !window.confirm(`¿Eliminar la habitación “${room.nombre}”?`)) return;

  hideMessage(elements.globalMessage);
  setBusy(true);
  try {
    await requestApi(`/api/productos/${room.id}`, { method: "DELETE" });
    await loadAdminData();
  } catch (error) {
    displayError(error);
  } finally {
    setBusy(false);
  }
});

elements.reservationForm.addEventListener("submit", async event => {
  event.preventDefault();
  hideMessage(elements.globalMessage);
  if (!elements.reservationForm.reportValidity()) return;

  setBusy(true);
  try {
    const reservationId = elements.reservationForm.elements.id.value;
    const payload = reservationRequestFromForm();
    await requestApi(`/api/reservas/${reservationId}`, {
      method: "PUT",
      body: JSON.stringify(payload)
    });
    elements.reservationForm.reset();
    elements.reservationForm.classList.add("d-none");
    await loadAdminData();
  } catch (error) {
    displayError(error);
  } finally {
    setBusy(false);
  }
});

elements.reservationCancel.addEventListener("click", () => {
  elements.reservationForm.reset();
  elements.reservationForm.classList.add("d-none");
});

elements.reservationsTable.addEventListener("click", async event => {
  const button = event.target.closest("button[data-action]");
  if (!button) return;
  const reservation = state.reservations.find(item => item.id === Number(button.dataset.id));
  if (!reservation) return;

  if (button.dataset.action === "edit-reservation") {
    editReservation(reservation);
    return;
  }
  if (button.dataset.action !== "delete-reservation" ||
      !window.confirm(`¿Eliminar la solicitud ${reservation.codigo}? Esta acción no se puede deshacer.`)) return;

  hideMessage(elements.globalMessage);
  setBusy(true);
  try {
    await requestApi(`/api/reservas/${reservation.id}`, { method: "DELETE" });
    await loadAdminData();
  } catch (error) {
    displayError(error);
  } finally {
    setBusy(false);
  }
});

async function initializeAdmin() {
  if (!adminClient) {
    elements.loginPanel.hidden = false;
    showMessage(elements.loginMessage, "Configura SUPABASE_URL y SUPABASE_PUBLISHABLE_KEY en frontend/config.js.");
    return;
  }

  adminClient.auth.onAuthStateChange((_event, session) => {
    window.setTimeout(() => {
      setSession(session);
      if (session) void loadAdminData();
    }, 0);
  });

  const { data, error } = await adminClient.auth.getSession();
  if (error) throw new Error(error.message);
  setSession(data.session);
  if (data.session) await loadAdminData();
}

initializeAdmin().catch(error => {
  elements.loginPanel.hidden = false;
  displayError(error, elements.loginMessage);
});

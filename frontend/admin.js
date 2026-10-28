const config = window.HOTEL_CONFIG || {};
const apiBaseUrl = typeof config.apiBaseUrl === "string" ? config.apiBaseUrl.replace(/\/+$/, "") : "";
const state = { categories: [], rooms: [], reservations: [] };

const elements = {
  error: document.querySelector("#admin-error"),
  roomForm: document.querySelector("#room-form"),
  roomId: document.querySelector("#room-id"),
  roomCategory: document.querySelector("#room-category"),
  roomsTable: document.querySelector("#rooms-table"),
  roomError: document.querySelector("#room-error"),
  roomSubmit: document.querySelector("#room-submit"),
  roomCancel: document.querySelector("#room-cancel"),
  reservationForm: document.querySelector("#reservation-form"),
  reservationId: document.querySelector("#reservation-id"),
  reservationRooms: document.querySelector("#reservation-rooms"),
  reservationsTable: document.querySelector("#reservations-table"),
  reservationsEmpty: document.querySelector("#reservations-empty"),
  reservationError: document.querySelector("#reservation-error"),
  reservationSubmit: document.querySelector("#reservation-submit"),
  reservationCancel: document.querySelector("#reservation-cancel")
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
  return new Intl.NumberFormat("es-PE", { style: "currency", currency: "PEN", maximumFractionDigits: 2 }).format(value);
}

async function requestJson(path, options = {}) {
  let response;
  try {
    response = await fetch(`${apiBaseUrl}${path}`, {
      ...options,
      headers: {
        Accept: "application/json",
        ...(options.body ? { "Content-Type": "application/json" } : {}),
        ...options.headers
      }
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

function showError(element, message) {
  element.textContent = message;
  element.classList.remove("d-none");
}

function clearError(element) {
  element.textContent = "";
  element.classList.add("d-none");
}

function renderRoomOptions() {
  elements.roomCategory.replaceChildren(...state.categories.map((category) =>
    new Option(category.nombre, String(category.id))
  ));
  elements.reservationRooms.replaceChildren(...state.rooms.map((room) =>
    new Option(room.nombre, String(room.id))
  ));
}

function renderRooms() {
  const categoryById = new Map(state.categories.map((category) => [category.id, category.nombre]));
  elements.roomsTable.innerHTML = state.rooms.map((room) => `
    <tr>
      <td><strong>${escapeHtml(room.nombre)}</strong><small>${escapeHtml(room.descripcion)}</small></td>
      <td>${escapeHtml(categoryById.get(room.categoriaId) || "Sin categoría")}</td>
      <td>${room.capacidad}</td>
      <td>${formatPrice(room.precioPorNoche)}</td>
      <td><div class="admin-actions"><button class="btn btn-sm btn-outline-brand" type="button" data-edit-room="${room.id}">Editar</button><button class="btn btn-sm btn-outline-danger" type="button" data-delete-room="${room.id}">Eliminar</button></div></td>
    </tr>`).join("");
  if (state.rooms.length === 0) {
    elements.roomsTable.innerHTML = '<tr><td colspan="5">No hay habitaciones en el catálogo.</td></tr>';
  }
}

function renderReservations() {
  const roomsById = new Map(state.rooms.map((room) => [room.id, room.nombre]));
  elements.reservationsTable.innerHTML = state.reservations.map((reservation) => {
    const roomNames = reservation.productosIds.map((id) => roomsById.get(id) || `Habitación ${id}`).join(", ");
    return `
      <tr>
        <td><strong>${escapeHtml(reservation.codigo)}</strong><small>${escapeHtml(new Date(reservation.creadaUtc).toLocaleString("es-PE"))}</small></td>
        <td>${escapeHtml(reservation.nombreContacto)}<small>${escapeHtml(reservation.correo)}</small></td>
        <td>${escapeHtml(reservation.fechaEntrada)} — ${escapeHtml(reservation.fechaSalida)}<small>${reservation.huespedes} huésped(es)</small></td>
        <td>${escapeHtml(roomNames)}</td>
        <td>${formatPrice(reservation.totalEstimado)}</td>
        <td><div class="admin-actions"><button class="btn btn-sm btn-outline-brand" type="button" data-edit-reservation="${reservation.id}">Editar</button><button class="btn btn-sm btn-outline-danger" type="button" data-delete-reservation="${reservation.id}">Eliminar</button></div></td>
      </tr>`;
  }).join("");
  elements.reservationsEmpty.classList.toggle("d-none", state.reservations.length > 0);
}

async function refreshData() {
  clearError(elements.error);
  try {
    const [categories, firstRoomPage, reservations] = await Promise.all([
      requestJson("/api/categorias"),
      requestJson("/api/productos?pagina=1&tamanoPagina=24"),
      requestJson("/api/reservas")
    ]);
    state.categories = categories;
    state.rooms = firstRoomPage.items;
    if (firstRoomPage.totalPaginas > 1) {
      const remainingPages = await Promise.all(Array.from(
        { length: firstRoomPage.totalPaginas - 1 },
        (_, index) => requestJson(`/api/productos?pagina=${index + 2}&tamanoPagina=24`)
      ));
      state.rooms.push(...remainingPages.flatMap((page) => page.items));
    }
    state.reservations = reservations;
    renderRoomOptions();
    renderRooms();
    renderReservations();
  } catch (error) {
    showError(elements.error, error.message);
  }
}

function getRoomPayload() {
  return {
    nombre: document.querySelector("#room-name").value.trim(),
    descripcion: document.querySelector("#room-description").value.trim(),
    precioPorNoche: Number(document.querySelector("#room-price").value),
    capacidad: Number(document.querySelector("#room-capacity").value),
    metrosCuadrados: Number(document.querySelector("#room-area").value),
    tipoCama: document.querySelector("#room-bed").value.trim(),
    categoriaId: Number(elements.roomCategory.value),
    caracteristicas: document.querySelector("#room-features").value.split(",").map((item) => item.trim()).filter(Boolean),
    imagenUrl: document.querySelector("#room-image").value.trim(),
    destacado: document.querySelector("#room-featured").checked
  };
}

function resetRoomForm() {
  elements.roomForm.reset();
  elements.roomId.value = "";
  elements.roomSubmit.textContent = "Crear habitación";
  elements.roomCancel.classList.add("d-none");
  clearError(elements.roomError);
}

function editRoom(id) {
  const room = state.rooms.find((item) => item.id === id);
  if (!room) return;
  elements.roomId.value = String(room.id);
  document.querySelector("#room-name").value = room.nombre;
  document.querySelector("#room-description").value = room.descripcion;
  document.querySelector("#room-price").value = String(room.precioPorNoche);
  document.querySelector("#room-capacity").value = String(room.capacidad);
  document.querySelector("#room-area").value = String(room.metrosCuadrados);
  document.querySelector("#room-bed").value = room.tipoCama;
  elements.roomCategory.value = String(room.categoriaId);
  document.querySelector("#room-features").value = room.caracteristicas.join(", ");
  document.querySelector("#room-image").value = room.imagenUrl;
  document.querySelector("#room-featured").checked = room.destacado;
  elements.roomSubmit.textContent = "Guardar cambios";
  elements.roomCancel.classList.remove("d-none");
  elements.roomForm.scrollIntoView({ behavior: "smooth", block: "center" });
}

function getReservationPayload() {
  return {
    nombreContacto: document.querySelector("#reservation-name").value.trim(),
    correo: document.querySelector("#reservation-email").value.trim(),
    fechaEntrada: document.querySelector("#reservation-checkin").value,
    fechaSalida: document.querySelector("#reservation-checkout").value,
    huespedes: Number(document.querySelector("#reservation-guests").value),
    productosIds: [...elements.reservationRooms.selectedOptions].map((option) => Number(option.value))
  };
}

function resetReservationForm() {
  elements.reservationForm.reset();
  elements.reservationId.value = "";
  elements.reservationSubmit.textContent = "Crear reserva";
  elements.reservationCancel.classList.add("d-none");
  clearError(elements.reservationError);
}

function editReservation(id) {
  const reservation = state.reservations.find((item) => item.id === id);
  if (!reservation) return;
  elements.reservationId.value = String(reservation.id);
  document.querySelector("#reservation-name").value = reservation.nombreContacto;
  document.querySelector("#reservation-email").value = reservation.correo;
  document.querySelector("#reservation-checkin").value = reservation.fechaEntrada;
  document.querySelector("#reservation-checkout").value = reservation.fechaSalida;
  document.querySelector("#reservation-guests").value = String(reservation.huespedes);
  for (const option of elements.reservationRooms.options) {
    option.selected = reservation.productosIds.includes(Number(option.value));
  }
  elements.reservationSubmit.textContent = "Guardar cambios";
  elements.reservationCancel.classList.remove("d-none");
  elements.reservationForm.scrollIntoView({ behavior: "smooth", block: "center" });
}

elements.roomForm.addEventListener("submit", async (event) => {
  event.preventDefault();
  clearError(elements.roomError);
  const id = elements.roomId.value;
  try {
    await requestJson(id ? `/api/productos/${id}` : "/api/productos", {
      method: id ? "PUT" : "POST",
      body: JSON.stringify(getRoomPayload())
    });
    resetRoomForm();
    await refreshData();
  } catch (error) {
    showError(elements.roomError, error.message);
  }
});

elements.reservationForm.addEventListener("submit", async (event) => {
  event.preventDefault();
  clearError(elements.reservationError);
  const id = elements.reservationId.value;
  try {
    await requestJson(id ? `/api/reservas/${id}` : "/api/reservas", {
      method: id ? "PUT" : "POST",
      body: JSON.stringify(getReservationPayload())
    });
    resetReservationForm();
    await refreshData();
  } catch (error) {
    showError(elements.reservationError, error.message);
  }
});

elements.roomCancel.addEventListener("click", resetRoomForm);
elements.reservationCancel.addEventListener("click", resetReservationForm);

document.addEventListener("click", async (event) => {
  const editRoomButton = event.target.closest("[data-edit-room]");
  if (editRoomButton) {
    editRoom(Number(editRoomButton.dataset.editRoom));
    return;
  }
  const deleteRoomButton = event.target.closest("[data-delete-room]");
  if (deleteRoomButton) {
    const id = Number(deleteRoomButton.dataset.deleteRoom);
    if (!window.confirm("¿Eliminar esta habitación del catálogo?")) return;
    try {
      await requestJson(`/api/productos/${id}`, { method: "DELETE" });
      await refreshData();
    } catch (error) {
      showError(elements.error, error.message);
    }
    return;
  }
  const editReservationButton = event.target.closest("[data-edit-reservation]");
  if (editReservationButton) {
    editReservation(Number(editReservationButton.dataset.editReservation));
    return;
  }
  const deleteReservationButton = event.target.closest("[data-delete-reservation]");
  if (deleteReservationButton) {
    const id = Number(deleteReservationButton.dataset.deleteReservation);
    if (!window.confirm("¿Eliminar esta solicitud de reserva?")) return;
    try {
      await requestJson(`/api/reservas/${id}`, { method: "DELETE" });
      await refreshData();
    } catch (error) {
      showError(elements.error, error.message);
    }
  }
});

refreshData();

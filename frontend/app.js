const API = (window.TURNOS_API || 'http://localhost:5031') + '/api';
const state = {
  token: null,
  user: null,
  selectedSlot: null,
  turnos: [],
  turnosPage: [],
  busyRefresh: false,
  page: 1,
  pageSize: 10,
  total: 0,
  totalPages: 1,
  catalogoActual: null,
  catalogoItems: [],
  catalogoTotal: 0,
  catalogoPage: 1,
  catalogoPageSize: 10,
  loading: {},
};

const $ = (id) => document.getElementById(id);
const views = ['dashboard', 'turnos', 'nuevo', 'catalogo'];

function toast(msg, type, duration = 3000) {
  const el = $('toast');
  el.textContent = msg;
  el.className = 'toast show' + (type ? ' toast-' + type : '');
  clearTimeout(toast._t);
  toast._t = setTimeout(() => el.classList.remove('show', 'toast-ok', 'toast-error'), duration);
}

function fmtDateTime(iso) {
  if (!iso) return '-';
  const d = new Date(iso);
  return d.toLocaleString('es-AR', { dateStyle: 'short', timeStyle: 'short' });
}
function fmtTime(iso) {
  if (!iso) return '-';
  const d = new Date(iso);
  return d.toLocaleTimeString('es-AR', { hour: '2-digit', minute: '2-digit' });
}
function ymd(d = new Date()) {
  const pad = (n) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
}
function escapeHtml(s) {
  return String(s ?? '').replace(/[&<>"']/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
}
function badge(estado) {
  const e = String(estado || '').toUpperCase();
  const labels = {
    PENDIENTE: 'Pendiente',
    CONFIRMADA: 'Confirmada',
    EN_ATENCION: 'En atención',
    ATENDIDA: 'Atendida',
    CANCELADA: 'Cancelada',
    NO_ASISTIO: 'No asistió',
  };
  const label = labels[e] || e || '-';
  const cls = e.toLowerCase().replace(/[^a-z_]/g, '');
  return `<span class="badge badge-${cls}">${escapeHtml(label)}</span>`;
}

function setLoading(key, isLoading) {
  state.loading[key] = isLoading;
  const btn = $('btn' + key.charAt(0).toUpperCase() + key.slice(1));
  if (btn) btn.disabled = isLoading;
}

async function api(path, opts = {}) {
  const headers = { 'Content-Type': 'application/json', ...(opts.headers || {}) };
  if (state.token) headers.Authorization = `Bearer ${state.token}`;
  const res = await fetch(API + path, { credentials: 'include', ...opts, headers });
  if (res.status === 401 && !opts._retry && !path.startsWith('/auth/login') && !path.startsWith('/auth/refresh')) {
    const ok = await refresh();
    if (ok) return api(path, { ...opts, _retry: true });
  }
  if (res.status === 204) return null;
  const text = await res.text();
  let data = null;
  try { data = text ? JSON.parse(text) : null; } catch { data = text; }
  if (!res.ok) {
    const msg = (data && (data.detail || data.title || data.message)) || `Error ${res.status}`;
    const err = new Error(msg);
    err.status = res.status;
    err.data = data;
    throw err;
  }
  return data;
}

async function refresh() {
  if (state.busyRefresh) return false;
  state.busyRefresh = true;
  try {
    const res = await fetch(API + '/auth/refresh', {
      method: 'POST',
      credentials: 'include',
      headers: { 'Content-Type': 'application/json' },
    });
    if (!res.ok) {
      state.token = null;
      state.user = null;
      return false;
    }
    const data = await res.json();
    state.token = data.accessToken;
    state.user = data.usuario;
    return true;
  } catch {
    state.token = null;
    state.user = null;
    return false;
  } finally {
    state.busyRefresh = false;
  }
}

function setCreateEnabled(enabled) {
  const btn = $('btnCrearTurno');
  if (btn) btn.disabled = !enabled;
}

function syncSession() {
  const logged = !!state.user;
  $('sessionName').textContent = logged ? state.user.nombre : 'No autenticado';
  $('sessionRole').textContent = logged ? `Rol: ${state.user.rol}` : 'Iniciá sesión para operar';
  $('btnLogout').classList.toggle('hidden', !logged);

  const panelBody = $('loginPanelBody');
  const panelSession = $('loginPanelSession');
  if (panelBody) panelBody.classList.toggle('hidden', logged);
  if (panelSession) panelSession.classList.toggle('hidden', !logged);
  const sessionText = $('loginSessionText');
  if (sessionText && logged) {
    sessionText.textContent = `Ingresaste como ${state.user.nombre} (${state.user.rol}). Podés operar desde el menú.`;
  }
  setCreateEnabled(logged && !!state.selectedSlot);
}

function showView(name) {
  views.forEach((v) => {
    const el = $('view-' + v);
    if (v === name) {
      el.classList.remove('hidden');
      // Pequeño delay para permitir la transición de opacidad
      requestAnimationFrame(() => { el.style.opacity = '1'; el.style.transform = 'none'; });
    } else {
      el.style.opacity = '0';
      el.style.transform = 'translateY(4px)';
      setTimeout(() => el.classList.add('hidden'), 220);
    }
    const nav = document.querySelector(`.nav-item[data-view="${v}"]`);
    if (nav) {
      const active = v === name;
      nav.classList.toggle('active', active);
      if (active) nav.setAttribute('aria-current', 'page');
      else nav.removeAttribute('aria-current');
    }
  });
  const titles = {
    dashboard: ['Inicio', 'Resumen operativo de la clínica.'],
    turnos: ['Agenda', 'Gestión y seguimiento de la agenda.'],
    nuevo: ['Nuevo turno', 'Reservá un turno según disponibilidad real.'],
    catalogo: ['Catálogos', 'Gestión de datos maestros del sistema.']
  };
  $('pageTitle').textContent = titles[name][0];
  $('pageSub').textContent = titles[name][1];
  if (name === 'turnos') loadTurnos();
  if (name === 'nuevo') loadFormData();
  if (name === 'catalogo') loadCatalogo(state.catalogoActual || 'doctores', 1);
}

async function checkHealth() {
  const dot = $('apiDot');
  const text = $('apiText');
  try {
    const res = await fetch((window.TURNOS_API || 'http://localhost:5031') + '/health');
    const data = await res.json().catch(() => ({}));
    if (res.ok && data.status === 'Healthy') {
      dot.className = 'dot ok';
      text.textContent = 'API: conectada';
    } else {
      dot.className = 'dot bad';
      text.textContent = 'API: degradada';
    }
  } catch {
    dot.className = 'dot bad';
    text.textContent = 'API: sin conexión';
  }
}

async function login(email, password) {
  const err = $('loginError');
  err.textContent = '';
  $('btnLogin').disabled = true;
  try {
    const data = await api('/auth/login', { method: 'POST', body: JSON.stringify({ email, password }) });
    state.token = data.accessToken;
    state.user = data.usuario;
    state.page = 1;
    syncSession();
    toast(`Bienvenido, ${data.usuario.nombre}`, 'ok');
    await loadDashboard();
    showView('dashboard');
  } catch (e) {
    err.textContent = e.message || 'No se pudo iniciar sesión.';
  } finally {
    $('btnLogin').disabled = false;
  }
}

async function logout() {
  try { await api('/auth/logout', { method: 'POST' }); } catch {}
  state.token = null;
  state.user = null;
  state.turnos = [];
  state.turnosPage = [];
  state.selectedSlot = null;
  state.page = 1;
  state.total = 0;
  state.totalPages = 1;
  syncSession();
  $('dashTurnosBody').innerHTML = '<tr><td colspan="5" class="empty">Iniciá sesión para ver turnos.</td></tr>';
  $('turnosBody').innerHTML = '<tr><td colspan="7" class="empty">Iniciá sesión para ver turnos.</td></tr>';
  $('turnosMeta').textContent = '0 resultados';
  $('pageIndicator').textContent = 'Página 1 de 1';
  setCreateEnabled(false);
  setStats([]);
  toast('Sesión cerrada.');
}

function setStats(items) {
  const total = items.length;
  const pendientes = items.filter((t) => t.estado === 'PENDIENTE').length;
  const confirmados = items.filter((t) => t.estado === 'CONFIRMADA').length;
  const today = ymd();
  const hoy = items.filter((t) => String(t.fechaInicio).slice(0, 10) === today).length;
  $('statTotal').textContent = String(total);
  $('statPendientes').textContent = String(pendientes);
  $('statConfirmados').textContent = String(confirmados);
  $('statHoy').textContent = String(hoy);
  $('todayLabel').textContent = new Date().toLocaleDateString('es-AR', { weekday: 'long', day: 'numeric', month: 'long' });
}

function renderDash(items) {
  const body = $('dashTurnosBody');
  if (!items.length) {
    body.innerHTML = '<tr><td colspan="5" class="empty">No hay turnos para mostrar.</td></tr>';
    return;
  }
  body.innerHTML = items.slice(0, 8).map((t) => `
    <tr>
      <td><span class="code-value mono">${escapeHtml(t.codigo)}</span></td>
      <td><span class="mono">${escapeHtml(fmtDateTime(t.fechaInicio))}</span></td>
      <td>${escapeHtml(t.paciente)}</td>
      <td>${escapeHtml(t.doctor)}</td>
      <td>${badge(t.estado)}</td>
    </tr>`).join('');
}

async function loadDashboard() {
  if (!state.user) return;
  try {
    const desde = ymd();
    const hasta = ymd(new Date(Date.now() + 30 * 86400000));
    const data = await api(`/turnos?desde=${encodeURIComponent(desde)}&hasta=${encodeURIComponent(hasta)}&pagina=1&tamano=50`);
    const items = data.items || [];
    state.turnos = items;
    setStats(items);
    renderDash(items);
  } catch (e) {
    $('dashTurnosBody').innerHTML = `<tr><td colspan="5" class="empty">${escapeHtml(e.message)}</td></tr>`;
  }
}

async function loadCatalogo(tipo, pagina = 1) {
  if (!state.user) return;
  const endpoints = {
    doctores: '/doctores?activo=true&tamano=100',
    pacientes: '/pacientes?activo=true&tamano=100',
    servicios: '/servicios?activo=true&tamano=100',
    especialidades: '/especialidades?activo=true&tamano=100',
    consultorios: '/consultorios?activo=true&tamano=100'
  };
  const url = endpoints[tipo];
  if (!url) return;

  state.catalogoActual = tipo;
  state.catalogoPage = pagina;

  try {
    const data = await api(`${url}&pagina=${pagina}`);
    state.catalogoItems = data.items || [];
    state.catalogoTotal = Number(data.total || 0);
    renderCatalogo();
  } catch (e) {
    toast('No se pudo cargar ' + tipo + ': ' + e.message, 'error');
  }
}

function renderCatalogo() {
  const body = $('catalogoBody');
  const title = $('catalogoTitle');
  const labels = {
    doctores: 'Doctores',
    pacientes: 'Pacientes',
    servicios: 'Servicios',
    especialidades: 'Especialidades',
    consultorios: 'Consultorios'
  };
  title.textContent = labels[state.catalogoActual] || 'Catálogo';

  const cols = {
    doctores: ['Nombre', 'Email', 'Especialidad', 'Matrícula', 'Acciones'],
    pacientes: ['Nombre', 'Apellidos', 'Nro. Historia', 'Email', 'Teléfono', 'Acciones'],
    servicios: ['Nombre', 'Especialidad', 'Duración', 'Precio', 'Acciones'],
    especialidades: ['Nombre', 'Descripción', 'Acciones'],
    consultorios: ['Nombre', 'Piso', 'Acciones']
  };

  const columnas = cols[state.catalogoActual] || [];
  const thead = `<tr>${columnas.map(c => `<th>${escapeHtml(c)}</th>`).join('')}</tr>`;

  let rows = '';
  if (state.catalogoItems.length === 0) {
    rows = `<tr><td colspan="${columnas.length}" class="empty">Sin registros.</td></tr>`;
  } else {
    rows = state.catalogoItems.map((item) => {
      const values = {
        doctores: [item.nombre, item.email, item.especialidad || '-', item.matricula || '-'],
        pacientes: [item.nombre, item.apellidos || '-', item.numeroHistoria, item.email || '-', item.telefono || '-'],
        servicios: [item.nombre, item.especialidad || '-', item.duracionMin + ' min', '$' + item.precio],
        especialidades: [item.nombre, item.descripcion || '-'],
        consultorios: [item.nombre, item.piso || '-']
      }[state.catalogoActual] || [];

      const celdas = values.map(v => `<td>${escapeHtml(String(v))}</td>`).join('');
      const btnEliminar = state.user.rol === 'ADMIN'
        ? `<button class="btn btn-danger btn-sm" onclick="eliminarCatalogo('${state.catalogoActual}', ${item.id})" type="button">Eliminar</button>`
        : '';

      return `<tr>${celdas}<td class="actions">${btnEliminar}</td></tr>`;
    }).join('');
  }

  $('catalogoThead').innerHTML = thead;
  $('catalogoTbody').innerHTML = rows;
  $('catalogoMeta').textContent = `${state.catalogoTotal} registro(s)`;
}

async function eliminarCatalogo(tipo, id) {
  if (!confirm('¿Está seguro de eliminar este registro?')) return;
  const endpoints = {
    doctores: '/doctores/',
    pacientes: '/pacientes/',
    servicios: '/servicios/',
    especialidades: '/especialidades/',
    consultorios: '/consultorios/'
  };
  try {
    await api(endpoints[tipo] + id, { method: 'DELETE' });
    toast('Registro eliminado.', 'ok');
    loadCatalogo(tipo, state.catalogoPage);
  } catch (e) {
    toast('No se pudo eliminar: ' + e.message, 'error');
  }
}

function actionButtons(t) {
  const rol = state.user ? state.user.rol : '';
  const e = t.estado;
  const btns = [];
  const clinica = ['ADMIN', 'DOCTOR', 'RECEPCION'].includes(rol);
  if (clinica && e === 'PENDIENTE') btns.push(`<button class="btn btn-ghost btn-sm" data-action="confirmar" data-id="${t.id}" type="button">Confirmar</button>`);
  if (clinica && (e === 'CONFIRMADA' || e === 'EN_ATENCION')) btns.push(`<button class="btn btn-ghost btn-sm" data-action="atender" data-id="${t.id}" type="button">${e === 'EN_ATENCION' ? 'Finalizar' : 'Atender'}</button>`);
  if (clinica && e === 'CONFIRMADA') btns.push(`<button class="btn btn-ghost btn-sm" data-action="no-asistio" data-id="${t.id}" type="button">No asistió</button>`);
  if ((clinica || rol === 'PACIENTE') && (e === 'PENDIENTE' || e === 'CONFIRMADA')) btns.push(`<button class="btn btn-danger btn-sm" data-action="cancelar" data-id="${t.id}" type="button">Cancelar</button>`);
  btns.push(`<button class="btn btn-ghost btn-sm" data-action="imprimir" data-id="${t.id}" type="button">Comprobante</button>`);
  return `<div class="actions">${btns.join('')}</div>`;
}

function renderPagination() {
  $('pageIndicator').textContent = `Página ${state.page} de ${state.totalPages}`;
  $('btnPrevPage').disabled = state.page <= 1;
  $('btnNextPage').disabled = state.page >= state.totalPages;
}

async function loadTurnos() {
  if (!state.user) {
    $('turnosBody').innerHTML = '<tr><td colspan="7" class="empty">Iniciá sesión para ver turnos.</td></tr>';
    $('turnosMeta').textContent = '0 resultados';
    renderPagination();
    return;
  }
  const desde = $('fDesde').value;
  const hasta = $('fHasta').value;
  const estado = $('fEstado').value;
  const params = new URLSearchParams({ pagina: String(state.page), tamano: String(state.pageSize) });
  if (desde) params.set('desde', desde);
  if (hasta) params.set('hasta', hasta);
  if (estado) params.set('estado', estado);

  $('turnosBody').innerHTML = '<tr><td colspan="7" class="empty">Cargando…</td></tr>';
  try {
    const data = await api('/turnos?' + params.toString());
    const items = data.items || [];
    state.turnosPage = items;
    state.total = Number(data.total || 0);
    state.totalPages = Math.max(1, Number(data.paginas || Math.ceil(state.total / state.pageSize) || 1));
    if (state.page > state.totalPages) {
      state.page = state.totalPages;
      return loadTurnos();
    }
    $('turnosMeta').textContent = `${state.total} resultado(s)`;
    renderPagination();
    if (!items.length) {
      $('turnosBody').innerHTML = '<tr><td colspan="7" class="empty">No hay turnos con esos filtros.</td></tr>';
      return;
    }
    $('turnosBody').innerHTML = items.map((t) => `
      <tr>
        <td><span class="code-value mono">${escapeHtml(t.codigo)}</span></td>
        <td><span class="mono">${escapeHtml(fmtDateTime(t.fechaInicio))}</span></td>
        <td>${escapeHtml(t.paciente)}</td>
        <td>${escapeHtml(t.doctor)}</td>
        <td>${escapeHtml(t.servicio)}</td>
        <td>${badge(t.estado)}</td>
        <td>${actionButtons(t)}</td>
      </tr>`).join('');
  } catch (e) {
    $('turnosBody').innerHTML = `<tr><td colspan="7" class="empty">${escapeHtml(e.message)}</td></tr>`;
    $('turnosMeta').textContent = 'Error al cargar';
  }
}

function printTurno(id) {
  const t = state.turnosPage.find((x) => String(x.id) === String(id)) || state.turnos.find((x) => String(x.id) === String(id));
  if (!t) { toast('No se encontró el turno para imprimir.'); return; }
  $('rCodigo').textContent = t.codigo || '-';
  $('rPaciente').textContent = t.paciente || '-';
  $('rDoctor').textContent = t.doctor || '-';
  $('rServicio').textContent = t.servicio || '-';
  $('rFecha').textContent = fmtDateTime(t.fechaInicio);
  $('rEstado').textContent = (t.estado || '-').replace(/_/g, ' ');
  $('rMotivo').textContent = t.motivoConsulta || 'Sin motivo indicado';
  document.body.classList.add('printing-receipt');
  $('receipt').classList.remove('hidden');
  window.print();
  setTimeout(() => {
    document.body.classList.remove('printing-receipt');
    $('receipt').classList.add('hidden');
  }, 300);
}

async function handleTurnoAction(action, id) {
  if (action === 'imprimir') { printTurno(id); return; }
  try {
    if (action === 'cancelar') {
      const motivo = window.prompt('Motivo de cancelación (opcional):', '') ?? '';
      await api(`/turnos/${id}/cancelar`, { method: 'PATCH', body: JSON.stringify({ motivo: motivo || null }) });
      toast('Turno cancelado.');
    } else if (action === 'confirmar') {
      await api(`/turnos/${id}/confirmar`, { method: 'PATCH' });
      toast('Turno confirmado.', 'ok');
    } else if (action === 'atender') {
      await api(`/turnos/${id}/atender`, { method: 'PATCH' });
      toast('Estado de atención actualizado.', 'ok');
    } else if (action === 'no-asistio') {
      await api(`/turnos/${id}/no-asistio`, { method: 'PATCH' });
      toast('Turno marcado como no asistió.');
    }
    await loadTurnos();
    await loadDashboard();
  } catch (e) {
    toast(e.message || 'No se pudo completar la acción.', 'error');
  }
}

async function loadFormData() {
  if (!state.user) return;
  const doctorSel = $('tDoctor');
  const servSel = $('tServicio');
  const pacSel = $('tPaciente');
  if (doctorSel.options.length > 0) {
    setCreateEnabled(!!state.selectedSlot);
    return;
  }
  try {
    const [doctores, servicios] = await Promise.all([
      api('/doctores?activo=true&tamano=100'),
      api('/servicios?activo=true&tamano=100'),
    ]);
    doctorSel.innerHTML = '<option value="">Seleccionar doctor</option>' + (doctores.items || []).map((d) => `<option value="${d.id}">${escapeHtml(d.nombre)}${d.especialidad ? ' — ' + escapeHtml(d.especialidad) : ''}</option>`).join('');
    servSel.innerHTML = '<option value="">Seleccionar servicio</option>' + (servicios.items || []).map((s) => `<option value="${s.id}">${escapeHtml(s.nombre)} (${s.duracionMin} min)</option>`).join('');
  } catch (e) {
    toast('No se pudieron cargar catálogos: ' + e.message);
  }

  pacSel.innerHTML = '';
  if (['ADMIN', 'RECEPCION', 'DOCTOR'].includes(state.user.rol)) {
    pacSel.disabled = false;
    try {
      const pacientes = await api('/pacientes?activo=true&tamano=100');
      pacSel.innerHTML = '<option value="">Seleccionar paciente</option>' + (pacientes.items || []).map((p) => `<option value="${p.id}">${escapeHtml((p.nombre || '') + ' ' + (p.apellidos || ''))} (${escapeHtml(p.numeroHistoria)})</option>`).join('');
    } catch (e) {
      pacSel.innerHTML = '<option value="">No disponible</option>';
    }
  } else {
    pacSel.innerHTML = '<option value="self">Mi paciente (sesión actual)</option>';
    pacSel.disabled = true;
  }
  setCreateEnabled(false);
}

function resetSlots(message) {
  state.selectedSlot = null;
  $('slots').innerHTML = `<p class="muted">${escapeHtml(message)}</p>`;
  setCreateEnabled(false);
}

async function loadSlots() {
  const doctorId = $('tDoctor').value;
  const servicioId = $('tServicio').value;
  const fecha = $('tFecha').value;
  resetSlots('Buscando disponibilidad…');
  if (!doctorId || !servicioId || !fecha) {
    resetSlots('Seleccioná doctor, servicio y fecha.');
    return;
  }
  try {
    const slots = await api(`/turnos/disponibles?doctorId=${encodeURIComponent(doctorId)}&servicioId=${encodeURIComponent(servicioId)}&fecha=${encodeURIComponent(fecha)}`);
    if (!slots.length) {
      resetSlots('No hay horarios disponibles para esa fecha.');
      return;
    }
    $('slots').innerHTML = slots.map((s) => `<button type="button" class="slot mono" data-inicio="${escapeHtml(s.inicio)}">${escapeHtml(fmtTime(s.inicio))}</button>`).join('');
    setCreateEnabled(false);
  } catch (e) {
    resetSlots(e.message || 'No se pudo cargar disponibilidad.');
  }
}

async function submitTurno(ev) {
  ev.preventDefault();
  const err = $('turnoError');
  const ok = $('turnoOk');
  err.textContent = '';
  ok.textContent = '';

  // Validación ligera en cliente
  if (!state.user) { err.textContent = 'Iniciá sesión primero.'; return; }
  if (!state.selectedSlot) { err.textContent = 'Seleccioná un horario disponible.'; return; }

  const doctorId = Number($('tDoctor').value);
  const servicioId = Number($('tServicio').value);
  const pacVal = $('tPaciente').value;
  const pacienteId = (pacVal && pacVal !== 'self') ? Number(pacVal) : null;
  if (['ADMIN', 'RECEPCION', 'DOCTOR'].includes(state.user.rol) && !pacienteId) {
    err.textContent = 'Seleccioná un paciente.';
    return;
  }

  setCreateEnabled(false);
  try {
    const body = {
      pacienteId,
      doctorId,
      servicioId,
      consultorioId: null,
      fechaInicio: state.selectedSlot,
      motivoConsulta: $('tMotivo').value || null,
      notas: null,
    };
    const turno = await api('/turnos', { method: 'POST', body: JSON.stringify(body) });
    ok.textContent = `Turno ${turno.codigo} creado para ${fmtDateTime(turno.fechaInicio)}.`;
    toast('Turno agendado correctamente.', 'ok');
    await loadSlots();
    await loadDashboard();
  } catch (e) {
    err.textContent = e.message || 'No se pudo crear el turno.';
    setCreateEnabled(!!state.selectedSlot);
    toast(e.message || 'No se pudo crear el turno.', 'error');
  }
}

function bind() {
  const btnMenu = $('btnMenu');
  const sidebarBackdrop = $('sidebarBackdrop');
  const closeMenu = () => {
    document.body.classList.remove('menu-open');
    if (btnMenu) btnMenu.setAttribute('aria-expanded', 'false');
  };
  const openMenu = () => {
    document.body.classList.add('menu-open');
    if (btnMenu) btnMenu.setAttribute('aria-expanded', 'true');
  };
  if (btnMenu) {
    btnMenu.addEventListener('click', () => {
      if (document.body.classList.contains('menu-open')) closeMenu(); else openMenu();
    });
  }
  if (sidebarBackdrop) sidebarBackdrop.addEventListener('click', closeMenu);
  document.addEventListener('keydown', (e) => { if (e.key === 'Escape') closeMenu(); });

  document.querySelectorAll('.nav-item[data-view]').forEach((btn) => {
    btn.addEventListener('click', () => {
      showView(btn.dataset.view);
      closeMenu();
    });
  });

  $('loginForm').addEventListener('submit', (e) => {
    e.preventDefault();
    login($('loginEmail').value.trim(), $('loginPassword').value);
  });
  $('btnLogout').addEventListener('click', logout);
  $('btnLogoutSecondary').addEventListener('click', logout);
  $('btnRefreshDash').addEventListener('click', loadDashboard);

  $('filtersForm').addEventListener('submit', (e) => {
    e.preventDefault();
    state.page = 1;
    loadTurnos();
  });

  $('btnPrevPage').addEventListener('click', () => {
    if (state.page > 1) { state.page -= 1; loadTurnos(); }
  });
  $('btnNextPage').addEventListener('click', () => {
    if (state.page < state.totalPages) { state.page += 1; loadTurnos(); }
  });

  $('turnosBody').addEventListener('click', (e) => {
    const btn = e.target.closest('[data-action]');
    if (btn) handleTurnoAction(btn.dataset.action, btn.dataset.id);
  });

  $('tDoctor').addEventListener('change', () => resetSlots('Seleccioná doctor, servicio y fecha.'));
  $('tServicio').addEventListener('change', () => resetSlots('Seleccioná doctor, servicio y fecha.'));
  $('tFecha').addEventListener('change', loadSlots);

  $('slots').addEventListener('click', (e) => {
    const btn = e.target.closest('.slot[data-inicio]');
    if (!btn) return;
    document.querySelectorAll('.slot.selected').forEach((n) => n.classList.remove('selected'));
    btn.classList.add('selected');
    state.selectedSlot = btn.dataset.inicio;
    setCreateEnabled(!!state.user);
  });

  $('turnoForm').addEventListener('submit', submitTurno);

  document.querySelectorAll('.demo-chip[data-email]').forEach((chip) => {
    chip.addEventListener('click', () => {
      $('loginEmail').value = chip.dataset.email;
      $('loginPassword').value = '';
      $('loginPassword').focus();
      $('loginError').textContent = '';
    });
  });
}

async function init() {
  bind();
  syncSession();
  const hoy = new Date();
  $('fDesde').value = ymd(hoy);
  $('fHasta').value = ymd(new Date(hoy.getTime() + 14 * 86400000));
  $('tFecha').value = ymd(new Date(hoy.getTime() + 86400000));
  $('todayLabel').textContent = hoy.toLocaleDateString('es-AR', { weekday: 'long', day: 'numeric', month: 'long' });
  renderPagination();
  setCreateEnabled(false);
  await checkHealth();
  const ok = await refresh();
  syncSession();
  if (ok) {
    await loadDashboard();
  }
}

init();

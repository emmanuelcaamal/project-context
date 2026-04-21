const TYPE_ICONS = { md: '📄', cs: '⚙️', pdf: '📑', txt: '📝', note: '📝' };
const MODEL_MODES = ['auto', 'claude', 'ollama'];
let state = { projects: [], activeId: null, tab: 'chat', modelMode: 'auto' };

async function api(method, path, body) {
  const res = await fetch(`/api/projects${path}`, {
    method,
    headers: { 'Content-Type': 'application/json' },
    body: body ? JSON.stringify(body) : undefined
  });
  if (!res.ok) throw new Error(await res.text());
  if (res.status === 204) return null;
  return res.json();
}

async function init() {
  state.projects = await api('GET', '');
  renderProjects();
  if (state.projects.length > 0) selectProject(state.projects[0].id);
  updateModelBadge();
}

function renderProjects() {
  document.getElementById('projectList').innerHTML = state.projects.map(p => `
    <div class="project-item ${p.id === state.activeId ? 'active' : ''}" onclick="selectProject('${p.id}')">
      <div class="project-dot" style="background:${p.color}"></div>
      <div class="project-name">${p.name}</div>
    </div>
  `).join('');
}

async function selectProject(id) {
  state.activeId = id;
  const p = state.projects.find(x => x.id === id);
  document.getElementById('projectTitle').textContent = p?.name ?? '—';
  renderProjects();
  const msgs = await api('GET', `/${id}/messages`);
  renderChat(msgs);
  const sources = await api('GET', `/${id}/sources`);
  renderSources(sources);
  updateSourcesCount(sources.length);
  document.getElementById('noProject').style.display = 'none';
  document.getElementById('chatArea').style.display = 'flex';
  document.getElementById('chatInputRow').style.display = 'flex';
}

function renderChat(messages) {
  const area = document.getElementById('chatArea');
  area.innerHTML = messages.map(m => `
    <div class="msg ${m.role}">
      <div class="avatar ${m.role}">${m.role === 'ai' ? 'AI' : 'E'}</div>
      <div class="msg-body">
        <div class="msg-text">${escHtml(m.text)}</div>
        <div class="msg-meta">${formatTime(m.createdAt)} · ${modelLabel(m.model)}</div>
      </div>
    </div>
  `).join('');
  area.scrollTop = area.scrollHeight;
}

function renderSources(sources) {
  const panel = document.getElementById('sourcesPanel');
  let html = sources.map(s => `
    <div class="source-card">
      <div class="source-icon">${TYPE_ICONS[s.type] ?? '📄'}</div>
      <div class="source-info">
        <div class="source-name">${escHtml(s.name)}</div>
        <div class="source-meta">${s.type.toUpperCase()} · ${formatSize(s.sizeBytes)}</div>
      </div>
      <button class="source-del" onclick="removeSource('${s.id}')">✕</button>
    </div>
  `).join('');
  html += `
    <div class="drop-zone" id="dropZone" onclick="openModal('add-source')"
      ondragover="event.preventDefault();this.classList.add('drag-over')"
      ondragleave="this.classList.remove('drag-over')"
      ondrop="handleDrop(event)">
      <div style="font-size:22px;margin-bottom:6px">+</div>
      <div>Arrastra archivos o haz clic para agregar</div>
      <div class="chip-row">
        <span class="chip">.md</span><span class="chip">.cs</span>
        <span class="chip">.pdf</span><span class="chip">.txt</span>
        <span class="chip">nota libre</span>
      </div>
    </div>
  `;
  panel.innerHTML = html;
}

async function removeSource(sourceId) {
  await api('DELETE', `/${state.activeId}/sources/${sourceId}`);
  const sources = await api('GET', `/${state.activeId}/sources`);
  renderSources(sources);
  updateSourcesCount(sources.length);
}

async function handleDrop(e) {
  e.preventDefault();
  document.getElementById('dropZone')?.classList.remove('drag-over');
  const files = Array.from(e.dataTransfer.files);
  for (const file of files) await uploadFile(file);
}

async function uploadFile(file) {
  const form = new FormData();
  form.append('file', file);
  const res = await fetch(`/api/projects/${state.activeId}/sources/upload`, { method: 'POST', body: form });
  if (res.ok) {
    const sources = await api('GET', `/${state.activeId}/sources`);
    renderSources(sources);
    updateSourcesCount(sources.length);
  }
}

async function sendMessage() {
  const input = document.getElementById('chatInput');
  const text = input.value.trim();
  if (!text || !state.activeId) return;
  input.value = '';
  input.style.height = 'auto';
  document.getElementById('sendBtn').disabled = true;

  // Mostrar mensaje del usuario inmediatamente
  const area = document.getElementById('chatArea');
  area.innerHTML += `
    <div class="msg user">
      <div class="avatar user">E</div>
      <div class="msg-body">
        <div class="msg-text">${escHtml(text)}</div>
        <div class="msg-meta">ahora</div>
      </div>
    </div>
  `;
  // Typing indicator
  const typing = document.createElement('div');
  typing.id = 'typing';
  typing.className = 'msg ai';
  typing.innerHTML = `<div class="avatar ai">AI</div><div class="msg-body"><div class="msg-text"><div class="typing"><div class="dot"></div><div class="dot"></div><div class="dot"></div></div></div></div>`;
  area.appendChild(typing);
  area.scrollTop = area.scrollHeight;

  try {
    const result = await api('POST', `/${state.activeId}/chat`, { projectId: state.activeId, text, mode: state.modelMode });
    document.getElementById('typing')?.remove();
    const msg = result.aiMsg;
    area.innerHTML += `
      <div class="msg ai">
        <div class="avatar ai">AI</div>
        <div class="msg-body">
          <div class="msg-text">${escHtml(msg.text)}</div>
          <div class="msg-meta">ahora · ${modelLabel(result.chosenModel)}</div>
        </div>
      </div>
    `;
    area.scrollTop = area.scrollHeight;
  } catch (e) {
    document.getElementById('typing')?.remove();
    area.innerHTML += `<div class="msg ai"><div class="avatar ai">AI</div><div class="msg-body"><div class="msg-text" style="color:#993C1D">Error: ${escHtml(e.message)}</div></div></div>`;
  }
  document.getElementById('sendBtn').disabled = false;
}

function handleChatKey(e) { if (e.key === 'Enter' && !e.shiftKey) { e.preventDefault(); sendMessage(); } }
function autoResize(el) { el.style.height = 'auto'; el.style.height = Math.min(el.scrollHeight, 120) + 'px'; }

function switchTab(tab) {
  state.tab = tab;
  ['chat', 'sources'].forEach(t => {
    document.getElementById(`tab${t.charAt(0).toUpperCase() + t.slice(1)}`).className = 'tab' + (t === tab ? ' active' : '');
    document.getElementById(`${t}View`).style.display = t === tab ? 'flex' : 'none';
  });
}

function cycleModel() {
  const idx = (MODEL_MODES.indexOf(state.modelMode) + 1) % MODEL_MODES.length;
  state.modelMode = MODEL_MODES[idx];
  updateModelBadge();
}

function updateModelBadge() {
  const dot = document.getElementById('modelDot');
  const label = document.getElementById('modelLabel');
  const note = document.getElementById('modelNote');
  const map = {
    auto: { color: '#1D9E75', label: 'Auto', note: 'Modo auto: simples → Ollama, complejos → Claude API' },
    claude: { color: '#534AB7', label: 'Claude API', note: 'Forzando Claude API (Haiku 4.5)' },
    ollama: { color: '#0F6E56', label: 'Ollama', note: 'Forzando Ollama local' }
  };
  const m = map[state.modelMode];
  dot.style.background = m.color;
  label.textContent = m.label;
  note.textContent = m.note;
}

function updateSourcesCount(n) {
  document.getElementById('sourcesCount').textContent = n > 0 ? `(${n})` : '';
}

// Modals
let currentModal = null;
function openModal(type) {
  currentModal = type;
  const box = document.getElementById('modalBox');
  if (type === 'new-project') {
    box.innerHTML = `
      <h3>Nuevo proyecto</h3>
      <input id="mName" placeholder="Nombre del proyecto" autofocus />
      <input id="mColor" type="color" value="#534AB7" style="width:60px;height:34px;padding:2px;cursor:pointer;margin-bottom:8px" />
      <div class="modal-row">
        <button class="modal-btn" onclick="closeModal()">Cancelar</button>
        <button class="modal-btn primary" onclick="createProject()">Crear</button>
      </div>`;
  } else if (type === 'add-source') {
    box.innerHTML = `
      <h3>Agregar fuente</h3>
      <input id="mSrcName" placeholder="Nombre (ej: README.md)" />
      <select id="mSrcType">
        <option value="md">Markdown (.md)</option>
        <option value="cs">Código fuente (.cs / .ts)</option>
        <option value="pdf">PDF / documento</option>
        <option value="txt">Texto / nota libre</option>
      </select>
      <textarea id="mSrcContent" placeholder="Pega aquí el contenido..." rows="6" style="resize:vertical"></textarea>
      <div class="modal-row">
        <button class="modal-btn" onclick="closeModal()">Cancelar</button>
        <button class="modal-btn primary" onclick="addSource()">Agregar</button>
      </div>`;
  } else if (type === 'config') {
    box.innerHTML = `
      <h3>Configuración de backends</h3>
      <input id="mApiKey" placeholder="Claude API Key (sk-ant-...)" type="password" />
      <input id="mClaudeModel" placeholder="Modelo Claude (haiku / sonnet)" value="claude-haiku-4-5-20251001" />
      <input id="mOllamaUrl" placeholder="Ollama URL" value="http://localhost:11434" />
      <input id="mOllamaModel" placeholder="Modelo Ollama" value="llama3" />
      <p style="font-size:11px;color:var(--text-muted);margin-bottom:8px">Estos valores se aplican en tiempo de ejecución vía la API. Para producción, configura en appsettings.json.</p>
      <div class="modal-row">
        <button class="modal-btn" onclick="closeModal()">Cerrar</button>
        <button class="modal-btn primary" onclick="saveConfig()">Guardar</button>
      </div>`;
  }
  document.getElementById('modalOverlay').style.display = 'flex';
  setTimeout(() => box.querySelector('input')?.focus(), 50);
}

function closeModal() { document.getElementById('modalOverlay').style.display = 'none'; }

async function createProject() {
  const name = document.getElementById('mName').value.trim();
  const color = document.getElementById('mColor').value;
  if (!name) return;
  const p = await api('POST', '', { name, color });
  state.projects.push(p);
  closeModal();
  renderProjects();
  selectProject(p.id);
}

async function addSource() {
  const name = document.getElementById('mSrcName').value.trim();
  const type = document.getElementById('mSrcType').value;
  const content = document.getElementById('mSrcContent').value.trim();
  if (!name || !content) return;
  await api('POST', `/${state.activeId}/sources`, { projectId: state.activeId, name, type, content });
  closeModal();
  const sources = await api('GET', `/${state.activeId}/sources`);
  renderSources(sources);
  updateSourcesCount(sources.length);
}

async function saveConfig() {
  // Guarda via endpoint de config (runtime only, no persiste al reinicio)
  await fetch('/api/config', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({
      claudeApiKey: document.getElementById('mApiKey').value,
      ollamaUrl: document.getElementById('mOllamaUrl').value,
      ollamaModel: document.getElementById('mOllamaModel').value
    })
  });
  closeModal();
}

// Helpers
function escHtml(s) { return (s ?? '').replace(/&/g,'&amp;').replace(/</g,'&lt;').replace(/>/g,'&gt;'); }
function formatSize(b) { return b < 1024 ? b + ' B' : b < 1048576 ? (b/1024).toFixed(1) + ' KB' : (b/1048576).toFixed(1) + ' MB'; }
function formatTime(iso) { try { return new Date(iso).toLocaleTimeString('es-MX', {hour:'2-digit',minute:'2-digit'}); } catch { return 'ahora'; } }
function modelLabel(m) { return m === 'claude' ? 'Claude API' : m === 'ollama' ? 'Ollama local' : m; }

init();

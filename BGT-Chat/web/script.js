const SUPABASE_URL = 'https://qdijufdszkfepnbjonqk.supabase.co';
const SUPABASE_KEY = 'eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJpc3MiOiJzdXBhYmFzZSIsInJlZiI6InFkaWp1ZmRzemtmZXBuYmpvbnFrIiwicm9sZSI6ImFub24iLCJpYXQiOjE3ODA5MTE2MjQsImV4cCI6MjA5NjQ4NzYyNH0.l5XU6UZMP66osjySwsmVi9JL9XUy-iulfw6XzcoyELk';

const HEADERS = {
  'Content-Type': 'application/json',
  'apikey': SUPABASE_KEY,
  'Authorization': `Bearer ${SUPABASE_KEY}`,
  'Prefer': 'return=minimal'
};

let currentUser = '';
let currentRoom = '';
let refreshTimer = null;
let lastMessageCount = 0;

// ── DOM refs ──
const loginScreen   = document.getElementById('login-screen');
const chatScreen    = document.getElementById('chat-screen');
const inputUsername = document.getElementById('inputUsername');
const inputRoomCode = document.getElementById('inputRoomCode');
const loginError    = document.getElementById('login-error');
const btnJoin       = document.getElementById('btnJoin');
const messageList   = document.getElementById('messageList');
const txtMessage    = document.getElementById('txtMessage');
const btnSend       = document.getElementById('btnSend');
const sendError     = document.getElementById('send-error');
const headerRoomCode = document.getElementById('headerRoomCode');
const headerUsername = document.getElementById('headerUsername');
const headerStatus   = document.getElementById('headerStatus');
const loadingIndicator = document.getElementById('loadingIndicator');

// ── Pre-fill room code from URL ?room= param ──
(function prefillRoom() {
  const params = new URLSearchParams(window.location.search);
  const room = params.get('room');
  if (room) inputRoomCode.value = room.trim().toUpperCase();
})();

// ── Helpers ──
function showError(el, msg) {
  el.textContent = msg;
  el.classList.remove('hidden');
}

function hideError(el) {
  el.classList.add('hidden');
  el.textContent = '';
}

function formatTime(isoString) {
  const d = new Date(isoString);
  const h = String(d.getHours()).padStart(2, '0');
  const m = String(d.getMinutes()).padStart(2, '0');
  return `${h}:${m}`;
}

// ── API ──
async function sendMessage(roomCode, username, messageText) {
  const res = await fetch(`${SUPABASE_URL}/rest/v1/messages`, {
    method: 'POST',
    headers: HEADERS,
    body: JSON.stringify({ room_code: roomCode, username, message_text: messageText })
  });
  if (!res.ok) {
    const err = await res.text();
    throw new Error(`Send failed (${res.status}): ${err}`);
  }
}

async function loadMessages(roomCode) {
  const res = await fetch(
    `${SUPABASE_URL}/rest/v1/messages?room_code=eq.${encodeURIComponent(roomCode)}&order=created_at.asc`,
    { headers: { 'apikey': SUPABASE_KEY, 'Authorization': `Bearer ${SUPABASE_KEY}` } }
  );
  if (!res.ok) throw new Error(`Load failed (${res.status})`);
  return res.json();
}

// ── Render messages ──
function renderMessages(messages) {
  if (messages.length === lastMessageCount) return;
  lastMessageCount = messages.length;

  const wasAtBottom = messageList.scrollHeight - messageList.scrollTop - messageList.clientHeight < 80;

  messageList.innerHTML = '';

  if (messages.length === 0) {
    messageList.innerHTML = '<div class="loading-indicator">No messages yet. Say hello! 👋</div>';
    return;
  }

  messages.forEach(msg => {
    const isSelf = msg.username === currentUser;

    const wrapper = document.createElement('div');
    wrapper.className = `msg-wrapper ${isSelf ? 'self' : 'other'}`;

    const meta = document.createElement('div');
    meta.className = 'msg-meta';
    meta.textContent = isSelf ? 'You' : msg.username;

    const bubble = document.createElement('div');
    bubble.className = 'msg-bubble';
    bubble.textContent = msg.message_text;

    const time = document.createElement('div');
    time.className = 'msg-time';
    time.textContent = formatTime(msg.created_at);

    wrapper.appendChild(meta);
    wrapper.appendChild(bubble);
    wrapper.appendChild(time);
    messageList.appendChild(wrapper);
  });

  if (wasAtBottom || lastMessageCount === messages.length) {
    messageList.scrollTop = messageList.scrollHeight;
  }
}

// ── Join room ──
btnJoin.addEventListener('click', joinRoom);
inputRoomCode.addEventListener('keydown', e => { if (e.key === 'Enter') joinRoom(); });
inputUsername.addEventListener('keydown', e => { if (e.key === 'Enter') joinRoom(); });

async function joinRoom() {
  hideError(loginError);
  const username = inputUsername.value.trim();
  const roomCode = inputRoomCode.value.trim().toUpperCase();

  if (!username) { showError(loginError, 'Username is required.'); inputUsername.focus(); return; }
  if (!roomCode) { showError(loginError, 'Room code is required.'); inputRoomCode.focus(); return; }

  currentUser = username;
  currentRoom = roomCode;

  headerRoomCode.textContent = `# ${roomCode}`;
  headerUsername.textContent = username;

  loginScreen.classList.add('hidden');
  chatScreen.classList.remove('hidden');

  lastMessageCount = 0;
  await refreshMessages();
  startRefresh();
  txtMessage.focus();
}

// ── Send ──
btnSend.addEventListener('click', handleSend);
txtMessage.addEventListener('keydown', e => { if (e.key === 'Enter' && !e.shiftKey) { e.preventDefault(); handleSend(); } });

async function handleSend() {
  hideError(sendError);
  const text = txtMessage.value.trim();
  if (!text) { showError(sendError, 'Message cannot be empty.'); txtMessage.focus(); return; }

  btnSend.disabled = true;
  try {
    await sendMessage(currentRoom, currentUser, text);
    txtMessage.value = '';
    lastMessageCount = 0; // force re-render on next refresh
    await refreshMessages();
  } catch (err) {
    showError(sendError, err.message || 'Failed to send message.');
  } finally {
    btnSend.disabled = false;
    txtMessage.focus();
  }
}

// ── Refresh ──
async function refreshMessages() {
  try {
    headerStatus.textContent = 'Connected';
    headerStatus.style.color = '#2ea043';
    const messages = await loadMessages(currentRoom);
    loadingIndicator && loadingIndicator.remove();
    renderMessages(messages);
  } catch {
    headerStatus.textContent = 'Reconnecting...';
    headerStatus.style.color = '#e3b341';
  }
}

function startRefresh() {
  if (refreshTimer) clearInterval(refreshTimer);
  refreshTimer = setInterval(refreshMessages, 3000);
}

// ── Leave ──
document.getElementById('btnLeave').addEventListener('click', () => {
  clearInterval(refreshTimer);
  refreshTimer = null;
  currentUser = '';
  currentRoom = '';
  lastMessageCount = 0;
  messageList.innerHTML = '<div class="loading-indicator" id="loadingIndicator">Loading messages...</div>';
  chatScreen.classList.add('hidden');
  loginScreen.classList.remove('hidden');
  inputUsername.focus();
});

const form = document.getElementById('meetingForm');
const statusEl = document.getElementById('status');
const openTeamsEl = document.getElementById('openTeams');
const transcriptEl = document.getElementById('transcript');
const summaryEl = document.getElementById('summary');
const keyPointsEl = document.getElementById('keyPoints');
const actionItemsEl = document.getElementById('actionItems');
const aiOutputEl = document.getElementById('aiOutput');
const recordsTableEl = document.getElementById('recordsTable');

const STORAGE_KEY = 'aft-demo-records';
let currentMeeting = null;
let currentRecap = null;

const extractItems = (text, matcher) =>
  text
    .split('\n')
    .map((line) => line.trim())
    .filter((line) => matcher.test(line));

const buildRecap = (transcript) => {
  const lines = transcript.split('\n').filter(Boolean);
  const decisionLines = extractItems(transcript, /(decid|approvat|concord)/i);
  const actionLines = extractItems(transcript, /(azione|attività|entro|follow-up|fare)/i);

  const summary = lines.length
    ? `Riunione con ${lines.length} interventi tracciati. Sono emerse priorità su continuità assistenziale, coordinamento MMG e monitoraggio follow-up.`
    : 'Transcript vuoto: impossibile generare una sintesi affidabile.';

  const keyPoints = decisionLines.length
    ? decisionLines.slice(0, 4)
    : [
        'Allineamento sul piano di convocazione AFT.',
        'Confermata necessità di verbale standard condiviso.',
        'Richiesta tracciamento strutturato delle attività in SharePoint.'
      ];

  const actionItems = actionLines.length
    ? actionLines.slice(0, 4)
    : [
        'Michele Russo: predisporre proposta architetturale light.',
        'Referente AFT: validare elenco partecipanti entro 48h.',
        'Segreteria: pubblicare verbale sintetico in SharePoint.'
      ];

  return { summary, keyPoints, actionItems };
};

const renderRecap = (recap) => {
  summaryEl.textContent = recap.summary;
  keyPointsEl.innerHTML = recap.keyPoints.map((item) => `<li>${item}</li>`).join('');
  actionItemsEl.innerHTML = recap.actionItems.map((item) => `<li>${item}</li>`).join('');
  aiOutputEl.classList.remove('hidden');
};

const loadRecords = () => JSON.parse(localStorage.getItem(STORAGE_KEY) || '[]');

const saveRecords = (records) => localStorage.setItem(STORAGE_KEY, JSON.stringify(records));

const renderRecords = () => {
  const records = loadRecords();
  recordsTableEl.innerHTML = records.length
    ? records
        .map(
          (r) => `
      <tr>
        <td>${r.aftGroup}</td>
        <td>${r.date} ${r.time}</td>
        <td>${r.host}</td>
        <td>${r.participants}</td>
        <td>${r.summary}</td>
      </tr>`
        )
        .join('')
    : '<tr><td colspan="5">Nessun record archiviato.</td></tr>';
};

form.addEventListener('submit', (event) => {
  event.preventDefault();
  const data = new FormData(form);

  currentMeeting = {
    aftGroup: data.get('aftGroup') || document.getElementById('aftGroup').value,
    host: data.get('host') || document.getElementById('host').value,
    date: data.get('meetingDate') || document.getElementById('meetingDate').value,
    time: data.get('meetingTime') || document.getElementById('meetingTime').value,
    participants: data.get('participants') || document.getElementById('participants').value,
    teamsLink: data.get('teamsLink') || document.getElementById('teamsLink').value
  };

  openTeamsEl.href = currentMeeting.teamsLink;
  statusEl.textContent = `Riunione ${currentMeeting.aftGroup} convocata da ${currentMeeting.host} il ${currentMeeting.date} alle ${currentMeeting.time}.`;
});

document.getElementById('generateRecap').addEventListener('click', () => {
  currentRecap = buildRecap(transcriptEl.value.trim());
  renderRecap(currentRecap);
});

document.getElementById('saveRecord').addEventListener('click', () => {
  if (!currentMeeting) {
    statusEl.textContent = 'Compila e convoca prima la riunione.';
    return;
  }

  if (!currentRecap) {
    statusEl.textContent = 'Genera prima il recap AI.';
    return;
  }

  const records = loadRecords();
  records.unshift({ ...currentMeeting, summary: currentRecap.summary });
  saveRecords(records);
  renderRecords();
  statusEl.textContent = 'Record salvato in archivio SharePoint (demo).';
});

document.getElementById('clearRecords').addEventListener('click', () => {
  localStorage.removeItem(STORAGE_KEY);
  renderRecords();
  statusEl.textContent = 'Archivio demo ripulito.';
});

renderRecords();

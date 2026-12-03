// ===== Задание 4. Информационная база медиафайлов (IndexedDB) =====
const DB_NAME = 'MediaGalleryDB';
const DB_VERSION = 1;
const tableBody = document.getElementById('mediaTableBody');
const sortBtn = document.getElementById('sortBtn');
const clearBtn = document.getElementById('clearBtn');
let newestFirst = true; // направление сортировки по индексу createdAt

function openDB() {
  return new Promise((resolve, reject) => {
    const request = indexedDB.open(DB_NAME, DB_VERSION);
    request.onupgradeneeded = (e) => {
      const db = e.target.result;
      if (!db.objectStoreNames.contains('media')) {
        const store = db.createObjectStore('media', {
          keyPath: 'id',
          autoIncrement: true
        });
        store.createIndex('createdAt', 'createdAt');
        store.createIndex('type', 'type');
      }
    };
    request.onsuccess = (e) => resolve(e.target.result);
    request.onerror = (e) => reject(e.target.error);
  });
}

async function saveMedia(blob, metadata = {}) {
  const db = await openDB();
  const tx = db.transaction('media', 'readwrite');
  const store = tx.objectStore('media');
  const record = {
    blob: blob,
    type: blob.type,
    name: metadata.name || `media_${Date.now()}`,
    description: metadata.description || '',
    createdAt: new Date().toISOString(),
    size: blob.size
  };
  return new Promise((resolve, reject) => {
    const request = store.add(record);
    request.onsuccess = () => resolve(request.result);
    request.onerror = () => reject(request.error);
  });
}

// Чтение записей через курсор по индексу createdAt: 'prev' — от новых к старым, 'next' — от старых к новым
async function getAllSorted(direction) {
  const db = await openDB();
  const index = db.transaction('media', 'readonly').objectStore('media').index('createdAt');
  return new Promise((resolve, reject) => {
    const result = [];
    const request = index.openCursor(null, direction);
    request.onsuccess = () => {
      const cursor = request.result;
      if (!cursor) return resolve(result);
      result.push(cursor.value);
      cursor.continue();
    };
    request.onerror = () => reject(request.error);
  });
}

// Общая обёртка для операций записи (delete / clear)
async function writeOperation(action) {
  const db = await openDB();
  const store = db.transaction('media', 'readwrite').objectStore('media');
  return new Promise((resolve, reject) => {
    const request = action(store);
    request.onsuccess = () => resolve();
    request.onerror = () => reject(request.error);
  });
}

const deleteMedia = (id) => writeOperation(store => store.delete(id));
const clearMedia = () => writeOperation(store => store.clear());

async function renderMediaTable() {
  const records = await getAllSorted(newestFirst ? 'prev' : 'next');
  tableBody.innerHTML = '';
  if (records.length === 0) {
    tableBody.innerHTML = '<tr><td colspan="6">База пуста — сохраните обработанное изображение.</td></tr>';
    return;
  }
  for (const record of records) {
    const url = URL.createObjectURL(record.blob);
    const row = document.createElement('tr');
    // ячейки заполняются через textContent: имя файла не вставляется как HTML
    const cells = ['', record.id, '', `${(record.size / 1024).toFixed(1)} КБ`,
      new Date(record.createdAt).toLocaleString('ru-RU'), ''].map(text => {
      const td = document.createElement('td');
      td.textContent = text;
      row.appendChild(td);
      return td;
    });
    const img = document.createElement('img');
    cells[0].appendChild(img);
    const desc = document.createElement('small');
    desc.textContent = record.description;
    cells[2].append(record.name, document.createElement('br'), desc);
    const deleteBtn = document.createElement('button');
    deleteBtn.textContent = 'Удалить';
    cells[5].appendChild(deleteBtn);
    img.src = url;
    img.alt = record.description || record.name;
    img.onload = () => URL.revokeObjectURL(url); // освобождаем память после отрисовки
    deleteBtn.addEventListener('click', async () => {
      await deleteMedia(record.id);
      renderMediaTable();
    });
    tableBody.appendChild(row);
  }
}

storeBtn.addEventListener('click', () => {
  canvas.toBlob(async (blob) => {
    const name = `${fileInput.files[0]?.name || 'image'}`;
    await saveMedia(blob, {
      name,
      description: appliedFilters.length ? `Фильтры: ${appliedFilters.join(', ')}` : 'Без обработки'
    });
    renderMediaTable();
  }, 'image/jpeg', 0.9);
});

sortBtn.addEventListener('click', () => {
  newestFirst = !newestFirst;
  sortBtn.textContent = newestFirst ? 'Сначала новые' : 'Сначала старые';
  renderMediaTable();
});

clearBtn.addEventListener('click', async () => {
  if (!confirm('Удалить все файлы из базы?')) return;
  await clearMedia();
  renderMediaTable();
});

renderMediaTable();

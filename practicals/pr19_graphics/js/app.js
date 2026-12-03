// ===================== Задание 2. Обработка изображения фильтром на Canvas =====================
const fileInput = document.getElementById('fileInput');
const canvas = document.getElementById('canvas');
const ctx = canvas.getContext('2d');
const grayscaleBtn = document.getElementById('grayscaleBtn');
const publishBtn = document.getElementById('publishBtn');
const previewContainer = document.getElementById('previewContainer');
const uploadBtn = document.getElementById('uploadBtn');
const saveDbBtn = document.getElementById('saveDbBtn');
const clearDbBtn = document.getElementById('clearDbBtn');
const uploadResult = document.getElementById('uploadResult');
const mediaGallery = document.getElementById('mediaGallery');

let currentImage = null;
let currentFileName = '';

fileInput.addEventListener('change', (e) => {
  const file = e.target.files[0];
  if (!file) return;
  currentFileName = file.name;
  const reader = new FileReader();
  reader.onload = (event) => {
    const img = new Image();
    img.onload = () => {
      canvas.width = img.width;
      canvas.height = img.height;
      ctx.drawImage(img, 0, 0);
      currentImage = img;
      grayscaleBtn.disabled = false;
      publishBtn.disabled = false;
      uploadBtn.disabled = false;
      saveDbBtn.disabled = false;
    };
    img.src = event.target.result;
  };
  reader.readAsDataURL(file);
});

grayscaleBtn.addEventListener('click', () => {
  if (!currentImage) return;
  const imageData = ctx.getImageData(0, 0, canvas.width, canvas.height);
  const data = imageData.data;
  for (let i = 0; i < data.length; i += 4) {
    const r = data[i];
    const g = data[i + 1];
    const b = data[i + 2];
    // Формула яркости (luminance)
    const gray = 0.299 * r + 0.587 * g + 0.114 * b;
    data[i] = gray;
    data[i + 1] = gray;
    data[i + 2] = gray;
  }
  ctx.putImageData(imageData, 0, 0);
});

// ===================== Задание 3. Публикация в клиентской галерее (Data URL) =====================
publishBtn.addEventListener('click', () => {
  const dataURL = canvas.toDataURL('image/jpeg', 0.9);
  const wrapper = document.createElement('div');
  wrapper.className = 'gallery-item';
  const img = document.createElement('img');
  img.src = dataURL;
  img.alt = 'Обработанное изображение';
  img.style.width = '100%';
  img.style.objectFit = 'cover';
  wrapper.appendChild(img);
  previewContainer.appendChild(wrapper);
});

// Загрузка на сервер через Fetch API
async function uploadToServer(dataURL) {
  const blob = await (await fetch(dataURL)).blob();
  const formData = new FormData();
  formData.append('file', blob, `edited_${Date.now()}.jpg`);
  const response = await fetch('/api/upload', {
    method: 'POST',
    body: formData
  });
  if (!response.ok) {
    throw new Error('Ошибка загрузки');
  }
  return await response.json(); // сервер возвращает URL или id
}

// Самостоятельная работа (задание 3): кнопка «Загрузить на сервер» и обработка ответа сервера
uploadBtn.addEventListener('click', async () => {
  const dataURL = canvas.toDataURL('image/jpeg', 0.9);
  try {
    const result = await uploadToServer(dataURL);
    // вывод URL загруженного файла под галереей
    uploadResult.textContent = `Файл загружен: ${result.url || result.id}`;
  } catch (err) {
    // Серверная часть недоступна: демонстрируем формирование FormData и выводим её содержимое в консоль
    const blob = await (await fetch(dataURL)).blob();
    const formData = new FormData();
    formData.append('file', blob, `edited_${Date.now()}.jpg`);
    for (const [key, value] of formData.entries()) {
      console.log('FormData:', key, value.name, value.type, `${value.size} байт`);
    }
    uploadResult.textContent = `Сервер недоступен (${err.message}). Содержимое FormData выведено в консоль (F12 → Console).`;
  }
});

// ===================== Задание 4. Ведение информационной базы медиафайлов на IndexedDB =====================
const DB_NAME = 'MediaGalleryDB';
const DB_VERSION = 1;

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

// Сохранение медиафайла (Blob)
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

// Извлечение всех записей и отображение в галерее.
// Самостоятельная работа: сортировка по дате добавления (от новых к старым) с использованием индекса createdAt
// и кнопка удаления для каждой записи.
async function loadMediaGallery(container) {
  const db = await openDB();
  const tx = db.transaction('media', 'readonly');
  const store = tx.objectStore('media');
  const request = store.index('createdAt').openCursor(null, 'prev'); // 'prev' — по убыванию даты
  const records = [];
  request.onsuccess = () => {
    const cursor = request.result;
    if (cursor) {
      records.push(cursor.value);
      cursor.continue();
      return;
    }
    container.innerHTML = '';
    records.forEach(record => {
      const url = URL.createObjectURL(record.blob);
      const item = document.createElement('div');
      item.className = 'gallery-item';
      const img = document.createElement('img');
      img.src = url;
      img.alt = record.description || record.name;
      img.onload = () => URL.revokeObjectURL(url); // освобождение памяти
      const caption = document.createElement('p');
      caption.className = 'caption';
      caption.textContent = `#${record.id} · ${record.name} · ${new Date(record.createdAt).toLocaleString('ru-RU')}`;
      const deleteBtn = document.createElement('button');
      deleteBtn.textContent = 'Удалить';
      deleteBtn.addEventListener('click', async () => {
        await deleteMedia(record.id);
        loadMediaGallery(container);
      });
      item.append(img, caption, deleteBtn);
      container.appendChild(item);
    });
  };
}

// Самостоятельная работа: удаление записи по id
async function deleteMedia(id) {
  const db = await openDB();
  const tx = db.transaction('media', 'readwrite');
  return new Promise((resolve, reject) => {
    const request = tx.objectStore('media').delete(id);
    request.onsuccess = () => resolve();
    request.onerror = () => reject(request.error);
  });
}

// Самостоятельная работа: «Очистить базу»
async function clearMedia() {
  const db = await openDB();
  const tx = db.transaction('media', 'readwrite');
  return new Promise((resolve, reject) => {
    const request = tx.objectStore('media').clear();
    request.onsuccess = () => resolve();
    request.onerror = () => reject(request.error);
  });
}

// Сохранение обработанного изображения из Canvas в IndexedDB
saveDbBtn.addEventListener('click', () => {
  canvas.toBlob(async (blob) => {
    await saveMedia(blob, {
      name: `edited_${currentFileName}`,
      description: `Обработанное изображение «${currentFileName}»`
    });
    loadMediaGallery(mediaGallery);
  }, 'image/jpeg', 0.9);
});

clearDbBtn.addEventListener('click', async () => {
  if (!confirm('Удалить все записи из базы медиафайлов?')) return;
  await clearMedia();
  loadMediaGallery(mediaGallery);
});

// При открытии страницы показываем содержимое базы
loadMediaGallery(mediaGallery);

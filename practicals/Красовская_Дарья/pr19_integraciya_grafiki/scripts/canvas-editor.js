// ===== Задание 2. Загрузка изображения и обработка фильтром на Canvas =====
const fileInput = document.getElementById('fileInput');
const canvas = document.getElementById('canvas');
const ctx = canvas.getContext('2d', { willReadFrequently: true }); // частое чтение пикселей
const grayscaleBtn = document.getElementById('grayscaleBtn');
const publishBtn = document.getElementById('publishBtn');
const previewContainer = document.getElementById('previewContainer');
const filterSelect = document.getElementById('filterSelect');
const resetBtn = document.getElementById('resetBtn');
const uploadBtn = document.getElementById('uploadBtn');
const storeBtn = document.getElementById('storeBtn');
const serverAnswer = document.getElementById('serverAnswer');

let currentImage = null;
let appliedFilters = []; // какие фильтры применены — пойдёт в описание записи базы

fileInput.addEventListener('change', (e) => {
  const file = e.target.files[0];
  if (!file) return;
  const reader = new FileReader();
  reader.onload = (event) => {
    const img = new Image();
    img.onload = () => {
      canvas.width = img.width;
      canvas.height = img.height;
      ctx.drawImage(img, 0, 0);
      currentImage = img;
      appliedFilters = [];
      [grayscaleBtn, publishBtn, filterSelect, resetBtn, uploadBtn, storeBtn].forEach(el => el.disabled = false);
    };
    img.src = event.target.result;
  };
  reader.readAsDataURL(file);
});

// Попиксельные фильтры. Каждый получает r, g, b и возвращает новый цвет.
const pixelFilters = {
  grayscale(r, g, b) {
    const gray = 0.299 * r + 0.587 * g + 0.114 * b; // формула яркости (luminance)
    return [gray, gray, gray];
  },
  sepia(r, g, b) {
    return [
      Math.min(255, 0.393 * r + 0.769 * g + 0.189 * b),
      Math.min(255, 0.349 * r + 0.686 * g + 0.168 * b),
      Math.min(255, 0.272 * r + 0.534 * g + 0.131 * b)
    ];
  },
  invert(r, g, b) {
    return [255 - r, 255 - g, 255 - b];
  }
};

grayscaleBtn.addEventListener('click', () => {
  if (!currentImage) return;
  const filter = pixelFilters[filterSelect.value];
  const imageData = ctx.getImageData(0, 0, canvas.width, canvas.height);
  const data = imageData.data; // RGBA: 4 элемента на пиксель
  for (let i = 0; i < data.length; i += 4) {
    const [r, g, b] = filter(data[i], data[i + 1], data[i + 2]);
    data[i] = r;
    data[i + 1] = g;
    data[i + 2] = b;
  }
  ctx.putImageData(imageData, 0, 0);
  appliedFilters.push(filterSelect.options[filterSelect.selectedIndex].text);
});

resetBtn.addEventListener('click', () => {
  if (!currentImage) return;
  ctx.drawImage(currentImage, 0, 0); // исходные пиксели из объекта Image
  appliedFilters = [];
});

// ===== Задание 3. Публикация результата в галерее (Data URL) =====
publishBtn.addEventListener('click', () => {
  const dataURL = canvas.toDataURL('image/jpeg', 0.9);
  const wrapper = document.createElement('div');
  wrapper.className = 'gallery-item';
  const img = document.createElement('img');
  img.src = dataURL;
  img.alt = 'Обработанное изображение';
  img.style.width = '100%';
  img.style.objectFit = 'cover';
  const caption = document.createElement('p');
  caption.className = 'caption';
  caption.textContent = appliedFilters.join(' + ') || 'Без фильтра';
  wrapper.append(img, caption);
  previewContainer.appendChild(wrapper);
});

// Загрузка на сервер: Data URL → Blob → FormData → POST
async function uploadToServer(dataURL) {
  const blob = await (await fetch(dataURL)).blob();
  const formData = new FormData();
  formData.append('file', blob, `edited_${Date.now()}.jpg`);
  const response = await fetch('/api/upload', {
    method: 'POST',
    body: formData
  });
  if (!response.ok) {
    throw new Error(`сервер ответил ${response.status}`);
  }
  return await response.json(); // сервер возвращает URL или id
}

uploadBtn.addEventListener('click', async () => {
  serverAnswer.textContent = 'Отправка…';
  try {
    const answer = await uploadToServer(canvas.toDataURL('image/jpeg', 0.9));
    // вывод URL загруженного файла (textContent — без вставки HTML из ответа сервера)
    serverAnswer.textContent = `Файл загружен: ${answer.url || answer.id}`;
  } catch (error) {
    // Сервера нет — показываем, что FormData сформирована правильно
    const blob = await new Promise(resolve => canvas.toBlob(resolve, 'image/jpeg', 0.9));
    const formData = new FormData();
    formData.append('file', blob, `edited_${Date.now()}.jpg`);
    console.group('Содержимое FormData');
    formData.forEach((value, key) => console.table({ поле: key, имя: value.name, тип: value.type, байт: value.size }));
    console.groupEnd();
    serverAnswer.textContent = `Загрузка не удалась (${error.message}). FormData сформирована — см. консоль разработчика.`;
  }
});

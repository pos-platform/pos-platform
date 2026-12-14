<script setup>
// Kiyim-kechak: model + o'lcham/rang variantlari.
// Har bir variant alohida mahsulot (o'z qoldig'i, shtrix-kodi) — kassa, ombor va chek o'zgarishsiz ishlaydi.
// Rejimlar: yangi model | mavjud modelga variant qo'shish | model umumiy maydonlarini tahrirlash.
import { ref, reactive, computed, watch } from 'vue'
import { productsApi } from '../api/catalog'
import { errorMessage, mediaUrl } from '../api/http'

const props = defineProps({
  categories: { type: Array, default: () => [] },
  stores: { type: Array, default: () => [] },
  suppliers: { type: Array, default: () => [] },
  // Mavjud model (tahrirlash): { variantGroupId, modelName, ... } yoki null — yangi model.
  group: { type: Object, default: null }
})
const emit = defineEmits(['close', 'saved'])

// Bolalar kiyimi uchun tayyor o'lcham to'plamlari — bir bosishda qo'shiladi.
const SIZE_PRESETS = [
  { label: "Bo'y (sm)", sizes: ['56', '62', '68', '74', '80', '86', '92', '98', '104', '110', '116', '122', '128', '134', '140'] },
  { label: 'Yosh', sizes: ['0-3 oy', '3-6 oy', '6-12 oy', '1-2 yosh', '2-3 yosh', '3-4 yosh', '4-5 yosh', '5-6 yosh', '6-7 yosh', '7-8 yosh'] },
  { label: 'Harf', sizes: ['XS', 'S', 'M', 'L', 'XL', 'XXL'] }
]
const COLOR_PRESETS = ['Oq', 'Qora', 'Pushti', "Ko'k", 'Qizil', 'Sariq', 'Yashil', 'Kulrang', 'Bej', 'Binafsha']

const isEdit = computed(() => !!props.group)
const tab = ref(isEdit.value ? 'model' : 'variants') // edit: 'model' | 'add'

const model = reactive({
  modelName: '',
  mxikCode: '',
  categoryId: '',
  price: 0,
  costPrice: 0,
  images: [],
  description: '',
  material: '',
  showOnline: true,
  supplierId: '',
  branchId: props.stores.length === 1 ? props.stores[0].id : ''
})

const sizes = ref([])
const colors = ref([])
const sizeInput = ref('')
const colorInput = ref('')
// Variant jadvali: kalit "size|color" → { quantity, price }
const grid = reactive({})
const existing = ref([]) // tahrirlashda mavjud variantlar

const saving = ref(false)
const uploading = ref(false)
const error = ref('')

if (props.group) {
  loadGroup()
}

async function loadGroup() {
  try {
    const list = await productsApi.variantGroup(props.group.variantGroupId)
    existing.value = list
    const first = list[0]
    Object.assign(model, {
      modelName: first.modelName || first.name,
      mxikCode: first.mxikCode || '',
      categoryId: first.categoryId,
      price: first.price,
      costPrice: first.costPrice,
      images: [first.imageUrl, ...(first.galleryUrls || [])].filter(Boolean),
      description: first.description || '',
      material: first.material || '',
      showOnline: first.showOnline !== false,
      supplierId: first.supplierId || '',
      branchId: first.branchId || model.branchId
    })
  } catch (e) {
    error.value = errorMessage(e)
  }
}

function addTokens(target, raw) {
  for (const part of String(raw).split(/[,;]/)) {
    const v = part.trim()
    if (v && !target.value.some(x => x.toLowerCase() === v.toLowerCase())) target.value.push(v)
  }
}
function addSize() { addTokens(sizes, sizeInput.value); sizeInput.value = '' }
function addColor() { addTokens(colors, colorInput.value); colorInput.value = '' }
// Template'da ref avtomatik ochiladi (array keladi), script'da esa ref — ikkalasini qabul qilamiz.
function toggleIn(target, v) {
  const arr = Array.isArray(target) ? target : target.value
  const i = arr.indexOf(v)
  if (i >= 0) arr.splice(i, 1)
  else {
    arr.push(v)
    // Avval jadvaldan olib tashlangan shu o'lcham/rangli variantlar qaytadi.
    removed.value = removed.value.filter(k => !k.split('|').includes(v))
  }
}

// O'lcham × rang kombinatsiyalari (rang yoki o'lchamdan biri bo'lmasa — faqat ikkinchisi).
const combos = computed(() => {
  const s = sizes.value.length ? sizes.value : [null]
  const c = colors.value.length ? colors.value : [null]
  const out = []
  for (const size of s) for (const color of c) {
    if (size === null && color === null) continue
    const exists = existing.value.some(e =>
      (e.size || '').toLowerCase() === (size || '').toLowerCase() &&
      (e.color || '').toLowerCase() === (color || '').toLowerCase())
    out.push({ key: `${size ?? ''}|${color ?? ''}`, size, color, exists })
  }
  return out
})
watch(combos, (list) => {
  for (const c of list) if (!grid[c.key]) grid[c.key] = { quantity: 0, price: '' }
}, { immediate: true })

// Jadvaldan olib tashlangan kombinatsiyalar (masalan "S Qizil" kerak emas).
const removed = ref([])
const visibleCombos = computed(() => combos.value.filter(c => !removed.value.includes(c.key)))
const newCombos = computed(() => visibleCombos.value.filter(c => !c.exists))
function removeCombo(key) { removed.value.push(key) }

const MAX_IMAGES = 10

async function onImages(e) {
  const files = Array.from(e.target.files || []).slice(0, MAX_IMAGES - model.images.length)
  e.target.value = ''
  if (!files.length) return
  uploading.value = true
  error.value = ''
  try {
    for (const file of files) {
      const res = await productsApi.uploadImage(file)
      model.images.push(res.url)
    }
  } catch (ex) {
    error.value = errorMessage(ex, 'Rasm yuklanmadi')
  } finally {
    uploading.value = false
  }
}
function removeImage(i) { model.images.splice(i, 1) }
function makeMain(i) { const [u] = model.images.splice(i, 1); model.images.unshift(u) }

async function saveVariants() {
  error.value = ''
  if (!model.modelName.trim()) { error.value = 'Model nomini kiriting'; return }
  if (!model.categoryId) { error.value = 'Kategoriyani tanlang'; return }
  if (model.mxikCode.trim() && !/^\d{17}$/.test(model.mxikCode.trim())) { error.value = "MXIK (ИКПУ) kodi 17 ta raqam bo'lishi kerak (tasnif.soliq.uz) yoki bo'sh qoldiring"; return }
  if (newCombos.value.length === 0) { error.value = "Kamida bitta yangi o'lcham yoki rang qo'shing"; return }
  const totalQty = newCombos.value.reduce((s, c) => s + (Number(grid[c.key]?.quantity) || 0), 0)
  if (totalQty > 0 && !model.branchId && props.stores.length > 1) { error.value = "Qoldiq kiritish uchun do'kon tanlang"; return }

  saving.value = true
  try {
    const created = await productsApi.createVariants({
      variantGroupId: props.group?.variantGroupId || null,
      modelName: model.modelName.trim(),
      mxikCode: model.mxikCode.trim(),
      categoryId: model.categoryId,
      price: Number(model.price) || 0,
      costPrice: Number(model.costPrice) || 0,
      imageUrl: model.images[0] || null,
      imageUrls: model.images,
      description: model.description?.trim() || null,
      material: model.material?.trim() || null,
      showOnline: model.showOnline,
      supplierId: model.supplierId || null,
      branchId: model.branchId || null,
      variants: newCombos.value.map(c => ({
        size: c.size,
        color: c.color,
        quantity: Number(grid[c.key]?.quantity) || 0,
        price: grid[c.key]?.price === '' || grid[c.key]?.price == null ? null : Number(grid[c.key].price)
      }))
    })
    emit('saved', `"${model.modelName.trim()}" — ${created.length} ta variant qo'shildi`)
  } catch (e) {
    error.value = errorMessage(e)
  } finally {
    saving.value = false
  }
}

async function saveModel() {
  error.value = ''
  if (!model.modelName.trim()) { error.value = 'Model nomini kiriting'; return }
  saving.value = true
  try {
    await productsApi.updateVariantGroup(props.group.variantGroupId, {
      modelName: model.modelName.trim(),
      categoryId: model.categoryId,
      price: applyPriceToAll.value ? Number(model.price) || 0 : null,
      costPrice: applyPriceToAll.value ? Number(model.costPrice) || 0 : null,
      imageUrl: model.images[0] || null,
      imageUrls: model.images,
      description: model.description?.trim() || null,
      material: model.material?.trim() || null,
      showOnline: model.showOnline
    })
    emit('saved', `"${model.modelName.trim()}" modeli yangilandi`)
  } catch (e) {
    error.value = errorMessage(e)
  } finally {
    saving.value = false
  }
}
const applyPriceToAll = ref(false)

function fmt(n) { return Number(n || 0).toLocaleString('ru-RU') }
</script>

<template>
  <div class="modal-overlay" @click.self="emit('close')">
    <div class="modal-box cm-box">
      <div class="modal-head">
        <h3>{{ isEdit ? `Model: ${model.modelName || '...'}` : "Yangi model (o'lcham / rang)" }}</h3>
        <button class="modal-x" @click="emit('close')">×</button>
      </div>

      <div v-if="isEdit" class="cm-tabs">
        <button :class="{ active: tab === 'model' }" @click="tab = 'model'">Umumiy ma'lumot</button>
        <button :class="{ active: tab === 'variants' }" @click="tab = 'variants'">+ Variant qo'shish</button>
      </div>

      <div class="modal-body">
        <div v-if="error" class="alert alert-error">{{ error }}</div>

        <!-- Umumiy (model) maydonlari -->
        <div v-if="!isEdit || tab === 'model'" class="cm-grid">
          <div class="cm-image">
            <label class="cm-img-drop">
              <img v-if="model.images[0]" :src="mediaUrl(model.images[0])" alt="" />
              <span v-else>{{ uploading ? 'Yuklanmoqda...' : '📷 Rasmlar' }}</span>
              <input type="file" accept="image/*" multiple style="display:none" @change="onImages" />
            </label>
            <div v-if="model.images.length" class="cm-thumbs">
              <div v-for="(u, i) in model.images" :key="u" class="cm-thumb" :class="{ main: i === 0 }" :title="i === 0 ? 'Asosiy rasm' : 'Asosiy qilish'" @click="makeMain(i)">
                <img :src="mediaUrl(u)" alt="" />
                <button type="button" title="O'chirish" @click.stop="removeImage(i)">×</button>
              </div>
              <label v-if="model.images.length < MAX_IMAGES" class="cm-thumb cm-thumb-add" title="Rasm qo'shish">
                {{ uploading ? '…' : '+' }}
                <input type="file" accept="image/*" multiple style="display:none" @change="onImages" />
              </label>
            </div>
            <span class="muted" style="font-size:11px">{{ model.images.length }}/{{ MAX_IMAGES }} · bosib asosiy qiling</span>
          </div>
          <div class="cm-fields">
            <div class="field">
              <label>Model nomi <span class="req-star">*</span></label>
              <input v-model="model.modelName" class="input" placeholder="Masalan: Ko'ylak Bella" />
            </div>
            <div class="row">
              <div class="field">
                <label>Kategoriya <span class="req-star">*</span></label>
                <select v-model="model.categoryId" class="select">
                  <option value="" disabled>Tanlang</option>
                  <option v-for="c in categories" :key="c.id" :value="c.id">{{ c.name }}</option>
                </select>
              </div>
              <div class="field">
                <label>Mato / tarkib</label>
                <input v-model="model.material" class="input" placeholder="100% paxta" />
              </div>
            </div>
            <div v-if="!isEdit || tab === 'variants'" class="field">
              <label>MXIK (ИКПУ) <span class="muted" style="font-weight:400">(ixtiyoriy)</span></label>
              <input v-model="model.mxikCode" class="input" inputmode="numeric" maxlength="17" placeholder="17 raqam — tasnif.soliq.uz (fiskal chek uchun)" />
            </div>
            <div class="row">
              <div class="field"><label>Tannarx</label><input v-model="model.costPrice" type="number" min="0" class="input" /></div>
              <div class="field"><label>Sotish narxi <span class="req-star">*</span></label><input v-model="model.price" type="number" min="0" class="input" /></div>
            </div>
            <label v-if="isEdit" class="cm-check">
              <input v-model="applyPriceToAll" type="checkbox" /> Narxni barcha variantlarga qo'llash
            </label>
            <div class="field">
              <label>Tavsif (Telegram / ilovada ko'rinadi)</label>
              <textarea v-model="model.description" class="input" rows="2" placeholder="Yumshoq mato, bayramona..." />
            </div>
            <div class="row">
              <div v-if="stores.length > 1 && !isEdit" class="field">
                <label>Do'kon</label>
                <select v-model="model.branchId" class="select">
                  <option value="">Umumiy</option>
                  <option v-for="s in stores" :key="s.id" :value="s.id">{{ s.name }}</option>
                </select>
              </div>
              <div v-if="!isEdit && suppliers.length" class="field">
                <label>Ta'minotchi</label>
                <select v-model="model.supplierId" class="select">
                  <option value="">—</option>
                  <option v-for="s in suppliers" :key="s.id" :value="s.id">{{ s.name }}</option>
                </select>
              </div>
            </div>
            <label class="cm-check"><input v-model="model.showOnline" type="checkbox" /> Online (Telegram / ilova) da ko'rsatilsin</label>
          </div>
        </div>

        <!-- Mavjud variantlar (tahrirlash) -->
        <div v-if="isEdit && tab === 'model'" class="cm-existing">
          <div class="cm-sub">Variantlar ({{ existing.length }})</div>
          <div class="cm-chips">
            <span v-for="v in existing" :key="v.id" class="cm-chip static">
              {{ [v.size, v.color].filter(Boolean).join(' · ') }} — <b>{{ fmt(v.quantity) }}</b> dona · {{ fmt(v.price) }}
            </span>
          </div>
          <p class="muted" style="font-size:12px;margin:6px 0 0">Qoldiq kirim / inventarizatsiya orqali o'zgaradi. Bitta variant narxi yoki shtrix-kodini ro'yxatdan tahrirlang.</p>
        </div>

        <!-- O'lcham / rang tanlash -->
        <template v-if="!isEdit || tab === 'variants'">
          <div class="cm-sub" style="margin-top:14px">O'lchamlar</div>
          <div class="cm-presets">
            <div v-for="p in SIZE_PRESETS" :key="p.label" class="cm-preset-row">
              <span class="cm-preset-label">{{ p.label }}:</span>
              <button v-for="s in p.sizes" :key="s" type="button" class="cm-chip" :class="{ on: sizes.includes(s) }" @click="toggleIn(sizes, s)">{{ s }}</button>
            </div>
          </div>
          <div class="cm-inline">
            <input v-model="sizeInput" class="input" placeholder="Boshqa o'lcham (vergul bilan): 146, 152" @keydown.enter.prevent="addSize" />
            <button type="button" class="btn btn-sm btn-outline" @click="addSize">Qo'shish</button>
          </div>
          <div v-if="sizes.length" class="cm-chips">
            <span v-for="s in sizes" :key="s" class="cm-chip on">{{ s }} <button type="button" @click="toggleIn(sizes, s)">×</button></span>
          </div>

          <div class="cm-sub" style="margin-top:14px">Ranglar <span class="muted" style="font-weight:400">(ixtiyoriy)</span></div>
          <div class="cm-presets">
            <div class="cm-preset-row">
              <button v-for="c in COLOR_PRESETS" :key="c" type="button" class="cm-chip" :class="{ on: colors.includes(c) }" @click="toggleIn(colors, c)">{{ c }}</button>
            </div>
          </div>
          <div class="cm-inline">
            <input v-model="colorInput" class="input" placeholder="Boshqa rang" @keydown.enter.prevent="addColor" />
            <button type="button" class="btn btn-sm btn-outline" @click="addColor">Qo'shish</button>
          </div>

          <div v-if="visibleCombos.length" class="cm-table-wrap">
            <table class="table cm-table">
              <thead>
                <tr><th>Variant</th><th style="width:110px">Qoldiq</th><th style="width:140px">Narx (bo'sh = model)</th><th style="width:36px"></th></tr>
              </thead>
              <tbody>
                <tr v-for="c in visibleCombos" :key="c.key" :class="{ 'cm-exists': c.exists }">
                  <td>
                    <b>{{ model.modelName || 'Model' }}</b> {{ [c.size, c.color].filter(Boolean).join(' ') }}
                    <span v-if="c.exists" class="muted" style="font-size:12px"> — allaqachon bor</span>
                  </td>
                  <td><input v-model="grid[c.key].quantity" type="number" min="0" class="input input-sm" :disabled="c.exists" /></td>
                  <td><input v-model="grid[c.key].price" type="number" min="0" class="input input-sm" :placeholder="fmt(model.price)" :disabled="c.exists" /></td>
                  <td><button v-if="!c.exists" type="button" class="cm-row-x" title="Bu variantni olib tashlash" @click="removeCombo(c.key)">×</button></td>
                </tr>
              </tbody>
            </table>
            <p v-if="removed.length" style="font-size:12px;margin:6px 0 0">{{ removed.length }} ta variant olib tashlandi · <a href="#" @click.prevent="removed = []">qaytarish</a></p>
            <p class="muted" style="font-size:12px;margin:6px 0 0">Har bir variantga ichki shtrix-kod avtomatik beriladi — yorliq chop etib yopishtirish mumkin.</p>
          </div>
        </template>

        <div class="cm-actions">
          <button type="button" class="btn btn-ghost" @click="emit('close')">Bekor qilish</button>
          <button v-if="isEdit && tab === 'model'" class="btn" :disabled="saving" @click="saveModel">{{ saving ? 'Saqlanmoqda...' : 'Saqlash' }}</button>
          <button v-else class="btn" :disabled="saving || !newCombos.length" @click="saveVariants">
            {{ saving ? 'Saqlanmoqda...' : `${newCombos.length} ta variantni saqlash` }}
          </button>
        </div>
      </div>
    </div>
  </div>
</template>

<style scoped>
.cm-box { max-width: 820px; width: 100%; }
.cm-tabs { display: flex; gap: 4px; padding: 0 20px; border-bottom: 1px solid var(--border); }
.cm-tabs button { background: none; border: none; padding: 10px 14px; cursor: pointer; font-weight: 600; color: var(--text-muted, #777); border-bottom: 2px solid transparent; }
.cm-tabs button.active { color: var(--primary, #2563eb); border-bottom-color: var(--primary, #2563eb); }
.cm-grid { display: grid; grid-template-columns: 140px 1fr; gap: 16px; }
.cm-image { display: flex; flex-direction: column; gap: 6px; align-items: center; }
.cm-img-drop { width: 140px; height: 170px; border: 1.5px dashed var(--border); border-radius: 12px; display: flex; align-items: center; justify-content: center; cursor: pointer; overflow: hidden; color: var(--text-muted, #888); }
.cm-thumbs { display: flex; flex-wrap: wrap; gap: 4px; width: 140px; }
.cm-thumb { position: relative; width: 32px; height: 40px; border-radius: 6px; overflow: hidden; border: 1.5px solid var(--border); cursor: pointer; display: flex; align-items: center; justify-content: center; }
.cm-thumb.main { border-color: var(--primary, #2563eb); }
.cm-thumb img { width: 100%; height: 100%; object-fit: cover; }
.cm-thumb button { position: absolute; top: 0; right: 0; width: 14px; height: 14px; line-height: 12px; padding: 0; border: none; border-radius: 0 0 0 6px; background: rgba(0,0,0,.6); color: #fff; font-size: 11px; cursor: pointer; }
.cm-thumb-add { border-style: dashed; color: var(--text-muted, #888); font-size: 18px; }
.cm-row-x { background: none; border: none; color: var(--danger, #dc2626); font-size: 18px; cursor: pointer; line-height: 1; }
.cm-img-drop img { width: 100%; height: 100%; object-fit: cover; }
.cm-fields .row { display: flex; gap: 10px; }
.cm-fields .row .field { flex: 1; }
.cm-check { display: flex; gap: 8px; align-items: center; font-size: 13px; margin: 4px 0 8px; cursor: pointer; }
.cm-sub { font-weight: 700; font-size: 13px; margin-bottom: 6px; }
.cm-presets { display: flex; flex-direction: column; gap: 6px; margin-bottom: 8px; }
.cm-preset-row { display: flex; flex-wrap: wrap; gap: 5px; align-items: center; }
.cm-preset-label { font-size: 12px; color: var(--text-muted, #777); min-width: 62px; }
.cm-chip { border: 1px solid var(--border); background: var(--surface, #fff); border-radius: 14px; padding: 3px 10px; font-size: 12.5px; cursor: pointer; }
.cm-chip.on { background: var(--primary, #2563eb); border-color: var(--primary, #2563eb); color: #fff; }
.cm-chip.static { cursor: default; background: var(--bg-soft, #f5f6f8); }
.cm-chip button { background: none; border: none; color: inherit; cursor: pointer; margin-left: 2px; }
.cm-chips { display: flex; flex-wrap: wrap; gap: 5px; margin: 6px 0; }
.cm-inline { display: flex; gap: 6px; margin-bottom: 4px; }
.cm-table-wrap { margin-top: 12px; max-height: 300px; overflow: auto; }
.cm-table td, .cm-table th { padding: 6px 8px; }
.cm-exists { opacity: 0.5; }
.input-sm { padding: 4px 8px; height: 30px; }
.cm-existing { margin-top: 12px; }
.cm-actions { display: flex; justify-content: flex-end; gap: 8px; margin-top: 16px; }
@media (max-width: 640px) { .cm-grid { grid-template-columns: 1fr; } }
</style>

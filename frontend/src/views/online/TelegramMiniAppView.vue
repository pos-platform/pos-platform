<script setup>
// Telegram Mini App — do'kon admini sozlamalari:
// 1) Bot ulash (@BotFather tokeni) → bot menyusiga "🛍 Do'kon" tugmasi avtomatik o'rnatiladi.
// 2) Buyurtma xabarlari keladigan chatlar (egasi / menejer / guruh).
// 3) Do'kon ko'rinishi: logo, rasmlar (karusel), nom, tavsif, rang, aloqa.
import { ref, reactive, computed, onMounted } from 'vue'
import { telegramStoreApi } from '../../api/catalog'
import { errorMessage, mediaUrl } from '../../api/http'

const loading = ref(true)
const saving = ref(false)
const err = ref('')
const ok = ref('')
const s = ref(null)

const form = reactive({
  botToken: '',
  notifyChatIds: [],
  displayName: '',
  description: '',
  logoUrl: '',
  brandColor: '#E91E63',
  coverImageUrls: [],
  supportPhone: '',
  supportTelegram: ''
})
const manualChat = ref('')
const chats = ref(null) // null — hali qidirilmagan
const chatsLoading = ref(false)
const uploading = ref('')
const post = reactive({ chatId: '', text: '', buttonText: '', directOpen: false, sending: false })

const enabled = computed(() => !!s.value?.enabled)
const step1Done = computed(() => !!s.value?.hasBotToken)
const step2Done = computed(() => (s.value?.notifyChatIds?.length || 0) > 0)
const step3Done = computed(() => !!(s.value?.logoUrl && s.value?.displayName))

function fill(v) {
  s.value = v
  Object.assign(form, {
    botToken: '',
    notifyChatIds: [...(v.notifyChatIds || [])],
    displayName: v.displayName || '',
    description: v.description || '',
    logoUrl: v.logoUrl || '',
    brandColor: v.brandColor || '#E91E63',
    coverImageUrls: [...(v.coverImageUrls || [])],
    supportPhone: v.supportPhone || '',
    supportTelegram: v.supportTelegram || ''
  })
}

async function load() {
  loading.value = true
  err.value = ''
  try {
    fill(await telegramStoreApi.get())
  } catch (e) {
    err.value = errorMessage(e)
  } finally {
    loading.value = false
  }
}

async function save(extra = {}, message = 'Saqlandi') {
  saving.value = true
  err.value = ''
  ok.value = ''
  try {
    const payload = {
      botToken: form.botToken.trim() ? form.botToken.trim() : null,
      notifyChatIds: form.notifyChatIds,
      displayName: form.displayName.trim() || null,
      description: form.description.trim() || null,
      logoUrl: form.logoUrl || null,
      brandColor: form.brandColor || null,
      coverImageUrls: form.coverImageUrls,
      supportPhone: form.supportPhone.trim() || null,
      supportTelegram: form.supportTelegram.trim() || null,
      ...extra
    }
    fill(await telegramStoreApi.update(payload))
    ok.value = message
  } catch (e) {
    err.value = errorMessage(e)
  } finally {
    saving.value = false
  }
}

function saveToken() {
  if (!form.botToken.trim()) { err.value = 'Tokenni kiriting'; return }
  save({}, 'Bot ulandi. Endi buyurtma xabarlari uchun chatni ulang.')
}
function disconnectBot() {
  if (!confirm("Botni uzasizmi? Mini App va buyurtma xabarlari ishlamay qoladi.")) return
  save({ botToken: '' }, 'Bot uzildi')
}

async function findChats() {
  chatsLoading.value = true
  err.value = ''
  try {
    chats.value = await telegramStoreApi.chats()
  } catch (e) {
    err.value = errorMessage(e)
  } finally {
    chatsLoading.value = false
  }
}
function toggleChat(id) {
  const i = form.notifyChatIds.indexOf(id)
  if (i >= 0) form.notifyChatIds.splice(i, 1)
  else form.notifyChatIds.push(id)
  save({}, 'Buyurtma chatlari saqlandi')
}
function addManualChat() {
  const v = manualChat.value.trim()
  if (!v) return
  if (!form.notifyChatIds.includes(v)) form.notifyChatIds.push(v)
  manualChat.value = ''
  save({}, 'Chat qo\'shildi')
}
function removeChat(id) {
  form.notifyChatIds = form.notifyChatIds.filter(x => x !== id)
  save({}, 'Chat olib tashlandi')
}
async function sendTest() {
  err.value = ''
  ok.value = ''
  try {
    const r = await telegramStoreApi.test()
    ok.value = r.failed ? `Yuborildi: ${r.sent}, yuborilmadi: ${r.failed} (bot guruhga qo'shilganini tekshiring)` : `Sinov xabari ${r.sent} ta chatga yuborildi`
  } catch (e) {
    err.value = errorMessage(e)
  }
}

async function upload(e, kind) {
  const files = Array.from(e.target.files || [])
  e.target.value = ''
  if (!files.length) return
  uploading.value = kind
  err.value = ''
  try {
    for (const file of files) {
      const { url } = await telegramStoreApi.uploadImage(file)
      if (kind === 'logo') form.logoUrl = url
      else if (form.coverImageUrls.length < 10) form.coverImageUrls.push(url)
    }
  } catch (ex) {
    err.value = errorMessage(ex, 'Rasm yuklanmadi')
  } finally {
    uploading.value = ''
  }
}
function moveCover(i, d) {
  const j = i + d
  if (j < 0 || j >= form.coverImageUrls.length) return
  const arr = form.coverImageUrls
  ;[arr[i], arr[j]] = [arr[j], arr[i]]
}

async function sendChannelPost() {
  err.value = ''
  ok.value = ''
  post.sending = true
  try {
    await telegramStoreApi.channelPost({
      chatId: post.chatId.trim(),
      text: post.text.trim() || null,
      buttonText: post.buttonText.trim() || null,
      directOpen: post.directOpen
    })
    ok.value = 'Post kanalga yuborildi ✅ Uni kanalda "Pin" qilib qo\'yishni unutmang.'
  } catch (e) {
    err.value = errorMessage(e)
  } finally {
    post.sending = false
  }
}

async function copy(text) {
  try { await navigator.clipboard.writeText(text); ok.value = 'Nusxalandi' } catch { /* */ }
}

onMounted(load)
</script>

<template>
  <div class="page-head">
    <div>
      <h2 style="margin:0">Telegram Mini App</h2>
      <p class="muted" style="margin:4px 0 0">Mijozlar do'koningizni Telegram ichida ochib, buyurtma beradi.</p>
    </div>
  </div>

  <div v-if="loading" class="muted" style="padding:32px;text-align:center">Yuklanmoqda...</div>

  <template v-else-if="s">
    <div v-if="err" class="alert alert-error">{{ err }}</div>
    <div v-if="ok" class="alert alert-success">{{ ok }}</div>

    <div v-if="!enabled" class="card tg-disabled">
      <h3>Telegram Mini App yoqilmagan</h3>
      <p>Bu imkoniyatni platforma administratori tashkilot sozlamalarida yoqadi. Yoqish uchun administrator bilan bog'laning.</p>
    </div>

    <template v-else>
      <!-- Holat va havola -->
      <div class="card tg-status">
        <div class="tg-steps">
          <span :class="{ done: step1Done }">1. Bot</span>
          <span :class="{ done: step2Done }">2. Buyurtma chati</span>
          <span :class="{ done: step3Done }">3. Ko'rinish</span>
        </div>
        <div v-if="s.startLink" class="tg-link">
          <div>
            <div class="muted" style="font-size:12px">Mijozlar uchun havola (kanal, Instagram, bio'ga qo'ying):</div>
            <a :href="s.startLink" target="_blank" rel="noopener"><b>{{ s.startLink }}</b></a>
          </div>
          <button class="btn btn-sm btn-outline" @click="copy(s.startLink)">Nusxalash</button>
        </div>
        <p v-if="s.hasBotToken && !s.miniAppUrl" class="tg-warn">
          ⚠️ Server sozlamasida <code>Telegram:MiniAppUrl</code> berilmagan — bot menyusidagi "Do'kon" tugmasi o'rnatilmadi.
        </p>
      </div>

      <!-- 1. Bot -->
      <div class="card">
        <h3 class="tg-h">1. Botni ulash</h3>
        <div v-if="s.hasBotToken" class="tg-bot">
          <div>✅ Ulangan: <b>@{{ s.botUsername }}</b> <span class="muted">(token {{ s.botTokenHint }})</span></div>
          <button class="btn btn-sm btn-ghost" :disabled="saving" @click="disconnectBot">Uzish</button>
        </div>
        <ol class="tg-howto">
          <li>Telegram'da <a href="https://t.me/BotFather" target="_blank" rel="noopener">@BotFather</a> ni oching va <code>/newbot</code> yozing.</li>
          <li>Bot nomi (masalan "SAYA KIDS") va username (masalan <code>saya_kids_bot</code>) kiriting.</li>
          <li>BotFather bergan tokenni shu yerga qo'ying va "Ulash"ni bosing.</li>
        </ol>
        <div class="tg-inline">
          <input v-model="form.botToken" class="input" :placeholder="s.hasBotToken ? 'Yangi token (botni almashtirish uchun)' : '123456789:AAF...'" autocomplete="off" />
          <button class="btn" :disabled="saving || !form.botToken.trim()" @click="saveToken">{{ saving ? '...' : 'Ulash' }}</button>
        </div>
      </div>

      <!-- 2. Buyurtma xabarlari -->
      <div class="card" :class="{ 'tg-locked': !s.hasBotToken }">
        <h3 class="tg-h">2. Buyurtmalar qayerga keladi?</h3>
        <p class="muted" style="margin-top:0">
          Har bir yangi buyurtma <b>"Online buyurtmalar"</b> oynasida (admin panel va kassa) paydo bo'ladi.
          Qo'shimcha ravishda bot quyidagi chatlarga to'liq tafsilot (mahsulot, o'lcham, manzil, telefon, summa) yuboradi.
        </p>
        <ol class="tg-howto">
          <li>Botingizga (<b>@{{ s.botUsername || 'bot' }}</b>) Telegram'dan <code>/start</code> yozing. Guruhga kelishi kerak bo'lsa — botni guruhga qo'shib, guruhda biror xabar yozing.</li>
          <li>"Chatlarni topish"ni bosing va kerakli chatni belgilang.</li>
        </ol>
        <div class="tg-inline">
          <button class="btn btn-outline" :disabled="chatsLoading || !s.hasBotToken" @click="findChats">{{ chatsLoading ? 'Qidirilmoqda...' : '🔎 Chatlarni topish' }}</button>
          <button class="btn btn-ghost" :disabled="!form.notifyChatIds.length" @click="sendTest">Sinov xabari yuborish</button>
        </div>
        <div v-if="chats" class="tg-chats">
          <div v-if="!chats.length" class="muted">Hech kim botga yozmagan. Botga <code>/start</code> yozib, qayta bosing.</div>
          <label v-for="c in chats" :key="c.id" class="tg-chat">
            <input type="checkbox" :checked="form.notifyChatIds.includes(c.id)" @change="toggleChat(c.id)" />
            <span>{{ c.type === 'private' ? '👤' : '👥' }} {{ c.title }}</span>
            <span class="muted" style="font-size:12px">{{ c.id }}</span>
          </label>
        </div>
        <div v-if="form.notifyChatIds.length" style="margin-top:10px">
          <div class="muted" style="font-size:12px;margin-bottom:4px">Ulangan chatlar:</div>
          <span v-for="id in form.notifyChatIds" :key="id" class="tg-pill">{{ id }} <button @click="removeChat(id)">×</button></span>
        </div>
        <details style="margin-top:8px">
          <summary class="muted" style="cursor:pointer;font-size:13px">Chat ID'ni qo'lda kiritish</summary>
          <div class="tg-inline" style="margin-top:6px">
            <input v-model="manualChat" class="input" placeholder="-1001234567890 yoki @kanal" />
            <button class="btn btn-sm btn-outline" @click="addManualChat">Qo'shish</button>
          </div>
        </details>
      </div>

      <!-- 3. Ko'rinish -->
      <div class="card">
        <h3 class="tg-h">3. Do'kon ko'rinishi</h3>
        <div class="tg-look">
          <div>
            <div class="muted" style="font-size:12px;margin-bottom:4px">Logotip</div>
            <label class="tg-logo">
              <img v-if="form.logoUrl" :src="mediaUrl(form.logoUrl)" alt="" />
              <span v-else>{{ uploading === 'logo' ? '...' : '+ Logo' }}</span>
              <input type="file" accept="image/*" style="display:none" @change="upload($event, 'logo')" />
            </label>
            <button v-if="form.logoUrl" class="btn btn-xs btn-ghost" @click="form.logoUrl = ''">Olib tashlash</button>
          </div>
          <div style="flex:1">
            <div class="field"><label>Do'kon nomi</label><input v-model="form.displayName" class="input" placeholder="SAYA KIDS" /></div>
            <div class="field"><label>Tavsif</label><textarea v-model="form.description" class="input" rows="3" placeholder="Bolalar uchun nafis kiyimlar. O'zbekiston bo'ylab yetkazib berish." /></div>
            <div class="tg-row">
              <div class="field"><label>Asosiy rang</label><input v-model="form.brandColor" type="color" class="input" style="height:38px;padding:2px" /></div>
              <div class="field"><label>Aloqa telefoni</label><input v-model="form.supportPhone" class="input" placeholder="+998 ..." /></div>
              <div class="field"><label>Telegram (admin)</label><input v-model="form.supportTelegram" class="input" placeholder="hadiyabonu_2003" /></div>
            </div>
          </div>
        </div>

        <div class="muted" style="font-size:12px;margin:12px 0 6px">Do'kon rasmlari (bosh sahifada aylanadi, 10 tagacha)</div>
        <div class="tg-covers">
          <div v-for="(u, i) in form.coverImageUrls" :key="u" class="tg-cover">
            <img :src="mediaUrl(u)" alt="" />
            <div class="tg-cover-actions">
              <button title="Chapga" @click="moveCover(i, -1)">‹</button>
              <button title="O'chirish" @click="form.coverImageUrls.splice(i, 1)">×</button>
              <button title="O'ngga" @click="moveCover(i, 1)">›</button>
            </div>
          </div>
          <label v-if="form.coverImageUrls.length < 10" class="tg-cover tg-cover-add">
            {{ uploading === 'cover' ? 'Yuklanmoqda...' : '+ Rasm qo\'shish' }}
            <input type="file" accept="image/*" multiple style="display:none" @change="upload($event, 'cover')" />
          </label>
        </div>

        <div style="display:flex;justify-content:flex-end;margin-top:14px">
          <button class="btn" :disabled="saving" @click="save({}, 'Do\'kon ko\'rinishi saqlandi')">{{ saving ? 'Saqlanmoqda...' : 'Saqlash' }}</button>
        </div>
      </div>

      <!-- 4. Kanal -->
      <div class="card" :class="{ 'tg-locked': !s.hasBotToken }">
        <h3 class="tg-h">4. Telegram kanalga ulash</h3>
        <p class="muted" style="margin-top:0">
          Kanal obunachilari bitta tugma bilan do'konni ochishi uchun kanalga <b>"🛍 Do'konni ochish"</b> tugmali post joylang va uni <b>pin</b> qiling.
        </p>
        <ol class="tg-howto">
          <li>Kanal → <b>Administratorlar</b> → <b>Administrator qo'shish</b> → <b>@{{ s.botUsername || 'bot' }}</b> ni tanlang, faqat <b>"Xabar joylash"</b> huquqini qoldiring.</li>
          <li>Pastda kanal manzilini yozib, "Postni yuborish"ni bosing. Keyin kanalda postni pin qiling.</li>
          <li>Kanal ma'lumotidagi (bio) havolani ham <code>{{ s.startLink || 't.me/bot?start=shop' }}</code> ga almashtiring.</li>
        </ol>
        <div class="tg-row">
          <div class="field"><label>Kanal</label><input v-model="post.chatId" class="input" placeholder="@saya_kids_uzb" /></div>
          <div class="field"><label>Tugma matni</label><input v-model="post.buttonText" class="input" maxlength="40" placeholder="🛍 Do'konni ochish" /></div>
        </div>
        <div class="field"><label>Post matni (bo'sh — standart matn)</label><textarea v-model="post.text" class="input" rows="3" placeholder="🛍 Endi Telegram ichida onlayn do'kon! Kiyimlarni ko'ring va bir necha bosishda buyurtma bering 👇" /></div>
        <label class="tg-chat" style="margin:6px 0 10px">
          <input v-model="post.directOpen" type="checkbox" />
          <span>Tugma do'konni <b>darhol</b> ochsin (BotFather'da "Main Mini App" yoqilgan bo'lsa — pastga qarang)</span>
        </label>
        <button class="btn" :disabled="post.sending || !post.chatId.trim() || !s.hasBotToken" @click="sendChannelPost">{{ post.sending ? 'Yuborilmoqda...' : '📢 Postni yuborish' }}</button>

        <details style="margin-top:14px">
          <summary style="cursor:pointer"><b>Ixtiyoriy:</b> do'kon bot chatisiz, to'g'ridan-to'g'ri ochilsin (BotFather)</summary>
          <ol class="tg-howto" style="margin-top:8px">
            <li><a href="https://t.me/BotFather" target="_blank" rel="noopener">@BotFather</a> → <code>/mybots</code> → <b>@{{ s.botUsername || 'bot' }}</b> → <b>Bot Settings</b> → <b>Configure Mini App</b> → <b>Enable Mini App</b>.</li>
            <li>URL so'raganda shuni yuboring:
              <div class="tg-inline" style="margin-top:4px">
                <code style="word-break:break-all">{{ s.miniAppUrl }}</code>
                <button v-if="s.miniAppUrl" class="btn btn-xs btn-outline" @click="copy(s.miniAppUrl)">Nusxalash</button>
              </div>
            </li>
            <li>Shundan keyin bot profilida <b>"Open App"</b> tugmasi chiqadi va <code>{{ s.directAppLink }}</code> havolasi do'konni darhol ochadi — yuqoridagi belgini yoqib post yuborishingiz mumkin.</li>
          </ol>
        </details>
      </div>

      <div class="card tg-info">
        <h3 class="tg-h">Qanday ishlaydi?</h3>
        <ul>
          <li>Mijoz botni ochadi → pastdagi <b>"🛍 Do'kon"</b> tugmasi Mini App'ni ochadi. <code>/start</code> yozsa — bot "Do'konni ochish" tugmasi bilan javob beradi.</li>
          <li>Birinchi marta telefon raqamini bir bosishda yuboradi (SMS kodsiz).</li>
          <li>Katalog — "Mahsulotlar"dagi <b>Online'da ko'rsatilsin</b> belgilangan, qoldig'i bor tovarlar. Kiyimlarda o'lcham/rang tanlanadi.</li>
          <li>Buyurtma <b>"Online buyurtmalar"</b> oynasiga <span class="tg-pill">✈️ Telegram</span> belgisi bilan tushadi va yuqoridagi chatlarga xabar keladi.</li>
          <li>Buyurtmani qabul qilsangiz, yo'lga chiqarsangiz yoki yetkazsangiz — mijozga bot orqali avtomatik xabar boradi.</li>
          <li>Yetkazish narxi, minimal summa, to'lov turlari — <router-link :to="{ name: 'online-store' }">Online do'kon</router-link> sozlamalarida.</li>
        </ul>
      </div>
    </template>
  </template>
</template>

<style scoped>
.card { margin-bottom: 14px; }
.tg-h { margin: 0 0 10px; font-size: 16px; }
.tg-disabled { text-align: center; padding: 32px; }
.tg-status { display: flex; flex-direction: column; gap: 10px; }
.tg-steps { display: flex; gap: 8px; flex-wrap: wrap; }
.tg-steps span { padding: 4px 12px; border-radius: 14px; background: var(--bg-soft, #f1f3f5); font-size: 13px; color: var(--text-muted, #777); }
.tg-steps span.done { background: #e8f5e9; color: #2e7d32; font-weight: 600; }
.tg-steps span.done::before { content: '✓ '; }
.tg-link { display: flex; align-items: center; justify-content: space-between; gap: 10px; padding: 10px 12px; background: #e3f2fd; border-radius: 10px; }
.tg-warn { margin: 0; font-size: 13px; color: #b26a00; }
.tg-bot { display: flex; align-items: center; justify-content: space-between; padding: 8px 12px; background: #e8f5e9; border-radius: 8px; margin-bottom: 10px; }
.tg-howto { margin: 0 0 10px; padding-left: 20px; font-size: 13px; line-height: 1.7; }
.tg-inline { display: flex; gap: 8px; }
.tg-inline .input { flex: 1; }
.tg-locked { opacity: 0.55; pointer-events: none; }
.tg-chats { margin-top: 10px; display: flex; flex-direction: column; gap: 6px; }
.tg-chat { display: flex; gap: 8px; align-items: center; padding: 8px 10px; border: 1px solid var(--border); border-radius: 8px; cursor: pointer; }
.tg-pill { display: inline-flex; align-items: center; gap: 4px; padding: 2px 8px; margin: 0 4px 4px 0; border-radius: 12px; background: #e3f2fd; color: #1565c0; font-size: 12px; }
.tg-pill button { background: none; border: none; cursor: pointer; color: inherit; }
.tg-look { display: flex; gap: 16px; align-items: flex-start; }
.tg-logo { width: 110px; height: 110px; border-radius: 50%; border: 1.5px dashed var(--border); display: flex; align-items: center; justify-content: center; overflow: hidden; cursor: pointer; color: var(--text-muted, #888); }
.tg-logo img { width: 100%; height: 100%; object-fit: cover; }
.tg-row { display: flex; gap: 10px; }
.tg-row .field { flex: 1; }
.tg-covers { display: flex; gap: 10px; flex-wrap: wrap; }
.tg-cover { position: relative; width: 150px; height: 100px; border-radius: 10px; overflow: hidden; border: 1px solid var(--border); }
.tg-cover img { width: 100%; height: 100%; object-fit: cover; }
.tg-cover-actions { position: absolute; bottom: 4px; left: 0; right: 0; display: flex; justify-content: center; gap: 4px; }
.tg-cover-actions button { background: rgba(0,0,0,.55); color: #fff; border: none; border-radius: 6px; width: 26px; height: 22px; cursor: pointer; }
.tg-cover-add { display: flex; align-items: center; justify-content: center; border-style: dashed; cursor: pointer; color: var(--text-muted, #888); font-size: 13px; }
.tg-info ul { margin: 0; padding-left: 20px; line-height: 1.8; font-size: 14px; }
@media (max-width: 720px) { .tg-look, .tg-row { flex-direction: column; } }
</style>

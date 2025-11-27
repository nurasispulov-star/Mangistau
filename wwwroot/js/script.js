document.addEventListener("DOMContentLoaded", () => {
    const sendBtn = document.getElementById("sendBtn");
    const userInput = document.getElementById("userInput");
    const chatBox = document.getElementById("chatBox");

    // Local Q&A and keyword-based responder: quick answers without server
    function getLocalResponse(text) {
        const q = text.toLowerCase().trim();

        // Exact / common-question mappings (5 canned Q&A pairs)
        const canned = [
            {
                keys: ['маңғыстауда қандай жұмыстар бар', 'маңғыстауда қандай жұмыстар бар?','қандай жұмыстар бар'],
                reply: 'Маңғыстауда жиі кездесетін жұмыс түрлері: мұнай-газ инженерлері, шебер-механиктер, жобалау инженерлері, full-stack әзірлеушілер, логистика және тасымалдау мамандары, туризм қызметкерлері және агро-өнеркәсіп персоналы.'
            },
            {
                keys: ['қай салаларда сұраныс бар', 'қай салаларда сұраныс бар?','сұраныс қандай салаларда'],
                reply: 'Негізгі сұраныс салалары: мұнай-газ, инженерия, IT, логистика және туризм. Әр салада техникалық және менеджмент мамандықтарына қажеттілік жоғары.'
            },
            {
                keys: ['орташа жалақы қандай', 'орташа жалақы қандай?','жалақы қанша'],
                reply: 'Орташа айлық жалақы (шамамен): мұнай-газ — 900,000 KZT; IT — 800,000 KZT; инженерия — 650,000 KZT; логистика — 520,000 KZT; туризм — 380,000 KZT.'
            },
            {
                keys: ['түлектердің жұмыспен қамтылуы қандай','түлектердің жұмысқа орналасу ықтималдығы қандай','түлектер қанша пайыз жұмысқа орналасады'],
                reply: 'Түлектердің жұмысқа орналасу ықтималдығы оқу орны мен мамандыққа байланысты: техникалық бағыттарда (инженерия, IT, мұнай-газ) 75-87% аралығында, гуманитарлық бағыттарда 50-60%.'
            },
            {
                keys: ['қай қалаларда көп жұмыс бар','қайда көп жұмыс бар','қалаларда қайда жұмыс көп'],
                reply: 'Ең көп жұмыс орындары: Ақтау қаласы — энергетика, IT және логистика; қабылдау орталықтары мен индустриалдық аймақтар — мұнай-газ жұмыстары; ауылдық өңірлер — агро-сектор.'
            }
        ];

        for (const item of canned) {
            for (const k of item.keys) {
                if (q === k || q.startsWith(k) || q.includes(k)) return item.reply;
            }
        }

        // Fallback keyword matches
        if (q.includes('ит') || q.includes('it') || q.includes('технолог'))
            return 'Маңғыстау аймағындағы IT саласының сұранысы өсуде. IT мамандығына сұраныс болжамы: жоғары.';
        if (q.includes('мұнай') || q.includes('газ') || q.includes('энергетик'))
            return 'Мұнай-газ саласы аймақ үшін негізгі сала — техникалық мамандықтарға сұраныс жоғары.';
        if (q.includes('логист') || q.includes('жүк'))
            return 'Логистикада менеджерлер мен тасымалдау операторлары сұранысқа ие.';
        if (q.includes('жалақы') || q.includes('ақы') || q.includes('табыс'))
            return 'Орташа айлық жалақы: IT — жоғары, мұнай-газ — ең жоғары, логистика мен қызмет көрсету — орта деңгей.';
        if (q.includes('түлек') || q.includes('статистик') || q.includes('орналас'))
            return 'Түлектердің жұмысқа орналасу ықтималдығы мамандық пен оқу орнына байланысты; техникалық бағыттарда жоғары.';
        if (q.includes('туризм'))
            return 'Туризм саласы өсуде; гидтер мен сервис-менеджерлер сұраныста.';
        // no local match
        return null;
    }

    // Improved send handler with timeout and fallback to server only when needed
    sendBtn.addEventListener("click", async () => {
        const text = userInput.value.trim();
        if (!text) return;

        chatBox.innerHTML += `<div class="user-msg">👤 ${escapeHtml(text)}</div>`;
        userInput.value = "";
        chatBox.scrollTop = chatBox.scrollHeight;

        // Try local responder first
        const local = getLocalResponse(text);
        if (local) {
            chatBox.innerHTML += `<div class="ai-msg">🤖 ${escapeHtml(local)}</div>`;
            chatBox.scrollTop = chatBox.scrollHeight;
            return;
        }

        // Otherwise call server with timeout and good error handling
        const controller = new AbortController();
        const timeout = setTimeout(() => controller.abort(), 25000); // 25s

        let replyShown = false;
        try {
            const resp = await fetch('/api/ai/ask', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ text }),
                signal: controller.signal
            });
            clearTimeout(timeout);

            if (!resp.ok) {
                let errText = await resp.text();
                try { errText = JSON.parse(errText).error || errText; } catch { }
                chatBox.innerHTML += `<div class="ai-msg error">⚠️ Қате: ${escapeHtml(String(errText))}</div>`;
                replyShown = true;
            } else {
                const data = await resp.json();
                chatBox.innerHTML += `<div class="ai-msg">🤖 ${escapeHtml(data.reply || String(data))}</div>`;
                replyShown = true;
            }
        } catch (err) {
            const msg = err.name === 'AbortError' ? 'Сұрау уақытынан тыс қалды (timeout).' : (err.message || String(err));
            chatBox.innerHTML += `<div class="ai-msg error">⚠️ Қате: ${escapeHtml(msg)}</div>`;
            replyShown = true;
        } finally {
            clearTimeout(timeout);
            if (replyShown) chatBox.scrollTop = chatBox.scrollHeight;
        }
    });

    // Allow Enter to send
    userInput.addEventListener('keydown', (e) => {
        if (e.key === 'Enter') { e.preventDefault(); sendBtn.click(); }
    });

    // Simple HTML escape to avoid injection when inserting into innerHTML
    function escapeHtml(unsafe) {
        return String(unsafe)
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;')
            .replace(/"/g, '&quot;')
            .replace(/'/g, '&#039;');
    }
});

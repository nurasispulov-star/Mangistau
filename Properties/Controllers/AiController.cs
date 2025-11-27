// ...existing code...
using System;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace MangystauJobMarket.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AiController : ControllerBase
    {
        private readonly IHttpClientFactory _httpFactory;
        private readonly ILogger<AiController> _logger;

        public AiController(IHttpClientFactory httpFactory, ILogger<AiController> logger)
        {
            _httpFactory = httpFactory;
            _logger = logger;
        }

        [HttpPost("ask")]
        public async Task<IActionResult> Ask([FromBody] UserQuestion question)
        {
            if (question == null || string.IsNullOrWhiteSpace(question.text))
                return BadRequest(new { error = "Сұрақ жіберілмеді." });

            var prompt = $"Маңғыстау жұмыс нарығы 2025–2055: {question.text}";

            var openAiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY");
            var hfToken = Environment.GetEnvironmentVariable("HF_TOKEN");
            var hfModel = Environment.GetEnvironmentVariable("HF_MODEL") ?? "gpt2";

            // OpenAI first
            if (!string.IsNullOrEmpty(openAiKey))
            {
                try
                {
                    var client = _httpFactory.CreateClient();
                    client.Timeout = TimeSpan.FromSeconds(30);
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", openAiKey);
                    client.DefaultRequestHeaders.Accept.Clear();
                    client.DefaultRequestHeaders.Accept.Add(new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json"));

                    var openAiPayload = new
                    {
                        model = "gpt-3.5-turbo",
                        messages = new[]
                        {
                            new { role = "system", content = "Сіз — қазақ тілінде қысқа нақты жауап беретін ассистентсіз." },
                            new { role = "user", content = prompt }
                        },
                        max_tokens = 500,
                        temperature = 0.7
                    };

                    var json = JsonSerializer.Serialize(openAiPayload);
                    var resp = await client.PostAsync("https://api.openai.com/v1/chat/completions", new StringContent(json, Encoding.UTF8, "application/json"));
                    var respStr = await resp.Content.ReadAsStringAsync();

                    if (!resp.IsSuccessStatusCode)
                        return StatusCode((int)resp.StatusCode, new { error = "OpenAI жауап қатесі", detail = respStr });

                    using var doc = JsonDocument.Parse(respStr);
                    var root = doc.RootElement;
                    if (root.TryGetProperty("choices", out var choices) && choices.GetArrayLength() > 0)
                    {
                        var first = choices[0];
                        if (first.TryGetProperty("message", out var message) && message.TryGetProperty("content", out var content))
                            return Ok(new { reply = content.GetString()?.Trim() });
                        if (first.TryGetProperty("text", out var text))
                            return Ok(new { reply = text.GetString()?.Trim() });
                    }

                    return Ok(new { reply = respStr });
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "OpenAI қателігі");
                    return StatusCode(500, new { error = "OpenAI-ге қосылу қателігі", detail = ex.Message });
                }
            }

            // Fallback: Hugging Face
            if (string.IsNullOrEmpty(hfToken))
            {
                // Script-based demo mode: intelligent responses based on keywords
                return Ok(new { reply = GenerateDemoResponse(question.text) });
            }

            var hfUrl = $"https://api-inference.huggingface.co/models/{hfModel}";
            var hfPayload = new
            {
                inputs = prompt,
                parameters = new { max_new_tokens = 150 },
                options = new { wait_for_model = true }
            };

            try
            {
                var client = _httpFactory.CreateClient();
                client.Timeout = TimeSpan.FromSeconds(30);
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", hfToken);
                client.DefaultRequestHeaders.Accept.Clear();
                client.DefaultRequestHeaders.Accept.Add(new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json"));

                var jsonHf = JsonSerializer.Serialize(hfPayload);
                var resp = await client.PostAsync(hfUrl, new StringContent(jsonHf, Encoding.UTF8, "application/json"));
                var respStr = await resp.Content.ReadAsStringAsync();

                if (!resp.IsSuccessStatusCode)
                {
                    try
                    {
                        using var errDoc = JsonDocument.Parse(respStr);
                        if (errDoc.RootElement.TryGetProperty("error", out var err))
                            return StatusCode((int)resp.StatusCode, new { error = err.GetString() });
                    }
                    catch { }
                    return StatusCode((int)resp.StatusCode, new { error = respStr });
                }

                try
                {
                    using var doc = JsonDocument.Parse(respStr);
                    var root = doc.RootElement;
                    if (root.ValueKind == JsonValueKind.Array && root.GetArrayLength() > 0)
                    {
                        var first = root[0];
                        if (first.TryGetProperty("generated_text", out var gt))
                            return Ok(new { reply = gt.GetString()?.Trim() });
                    }
                    if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("generated_text", out var gt2))
                        return Ok(new { reply = gt2.GetString()?.Trim() });

                    return Ok(new { reply = respStr });
                }
                catch (JsonException)
                {
                    return Ok(new { reply = respStr });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "HF қателігі");
                return StatusCode(500, new { error = "HF-ке қосылу мүмкін болмады.", detail = ex.Message });
            }
        }

        private string GenerateDemoResponse(string userQuestion)
        {
            var q = userQuestion.ToLower();

            // Keywords and context-based responses
            if (q.Contains("ит") || q.Contains("it") || q.Contains("технолог"))
                return "Маңғыстау аймағындағы IT сектор 2025-2055 жылдар аралығында күрт өсу болжамдарын көрсетеді. IT мамандықтарының сұранысы 75% - ға дейін өседі. Оқу орындары: Астана IT Академиясы (филиалы), техникалық колледждер.";

            if (q.Contains("мұнай") || q.Contains("газ") || q.Contains("энергетик"))
                return "Мұнай-газ сектори Маңғыстаудағы еңбек нарығының негіздерінің бірі. 2025-2055 жылдарда 55% сұраныс өсуі күтіледі. Інженерлік мамандықтар ең сұранысты. Ақтау Техникалық Колледжі түлектерінің 82% жұмыспен қамталған.";

            if (q.Contains("логистик") || q.Contains("логист"))
                return "Логистика сектори Маңғыстау аймағының географиялық орналасуына байланысты тез өсіп жатыр. Болжамалар 70% сұраныс өсуін көрсетеді. Логистика менеджерлері, жүк таспасы бөлшектеушілері сұранысты мамандықтар.";

            if (q.Contains("ауыл") || q.Contains("агро") || q.Contains("ұрық"))
                return "Ауыл шаруашылығы салалы дамуы аз болса да, өндіктіктің 60% әлеуеті баршылығын құраса сүйсіндік. Агрономдар, фермер-әйелдер сұранысты. Оқу орындары - жергілік ауыл шаруашылығы колледждері.";

            if (q.Contains("туризм") || q.Contains("туристі"))
                return "Туризм Маңғыстаудағы дамалмалы секторлардың бірі. Каспий теңізінің туристік әлеуеті 65% болжамдарын құрайды. Туризм менеджерлері, гид-аудармалаушылар қажет.";

            if (q.Contains("жалақы") || q.Contains("оклад") || q.Contains("табыс"))
                return "Маңғыстау аймағындағы орташа айлық жалақы: IT - 800,000 KZT; мұнай-газ - 900,000 KZT; инженерия - 650,000 KZT; логистика - 520,000 KZT; туризм - 380,000 KZT. Деректер 2025 ж. мәндері бойынша.";

            if (q.Contains("түлек") || q.Contains("окончил") || q.Contains("білім"))
                return "Түлектердің жұмысқа орналасуы оқу орнын таңдағандығына байланысты. Техникалық бағыттар (инженерия, ІТ, мұнай-газ) 80-87% орналасқанын көрсетеді. Экономика және гуманитарлық бағыттар 50-60% деңгейінде.";

            if (q.Contains("болашақ") || q.Contains("бөлек") || q.Contains("2055"))
                return "2055 жылға арай Маңғыстау жұмыс нарығындағы болашақ: ІТ және мұнай-газ сектори ведомістік өсімі, жаңа салалар пайда болуы, түлектердің саны 9000-ге дейін өсуі күтіледі.";

            if (q.Contains("қайда") || q.Contains("орналас") || q.Contains("где"))
                return "Маңғыстау аймағындағы негіздегі жұмыс орындары: Ақтау қ. (энергетика, ІТ, логистика), Мангышлақ ауданы (мұнай-газ өндіктігі), ауыл аудандары (ауыл шаруашылығы). Карталарда бірінші қарастырыңыз.";

            // Default response if no keywords match
            return "Маңғыстау жұмыс нарығы туралы сұрақыңыз үшін рахмет. Өндіктіктер бөлімінде 'Графиктер', 'Карталар', 'Мүмкіндіктер' бөліміне қарап, төмен жалдырмалы мәліметтерді аластыңыз. Конкретті сала туралы сұрау салсаңыз, анықырақ жауап беріп құра аламын.";
        }
    }

    public class UserQuestion
    {
        public string? text { get; set; }
    }
}
// ...existing code...
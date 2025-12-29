using Microsoft.AspNetCore.Mvc;
using System.Text;
using Newtonsoft.Json;
using System.Net.Http;
using System.Threading.Tasks;
using System.Collections.Generic;
using System;
using Microsoft.Extensions.Configuration;

namespace GiftWise.Controllers
{
    public class HediyeOneri
    {
        public string UrunAdi { get; set; }
        public string Fiyat { get; set; }
        public string Aciklama { get; set; }
    }

    public class HomeController : Controller
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;

        public HomeController(IConfiguration configuration)
        {
            _httpClient = new HttpClient();
            _configuration = configuration;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Oneriler(string cinsiyet, int yas, string burc, string hobi, string takim, string kisiselNot, bool trendModu)
        {
            string apiKey = _configuration["Gemini:ApiKey"];
            
            // 🔥 KESİN ÇÖZÜM: 'gemini-2.5-flash-lite'
            // Listende VAR (Satır 245 civarı).
            // 'Lite' olduğu için kotası boldur ve hata vermez.
            string url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash-lite:generateContent?key={apiKey}";

            string trendTalimati = "";
            if (trendModu)
            {
                trendTalimati = "ÖNEMLİ EK TALİMAT: Lütfen klasik öneriler yerine, şu an sosyal medyada (TikTok, Instagram) viral olan, 2025 trendlerine uygun ve popüler ürünleri özellikle seç. Eski moda şeyler önerme.";
            }

            var prompt = $@"
                Sen dünyanın en iyi hediye danışmanısın. Aşağıdaki profili analiz et ve en uygun 3 hediyeyi öner.
                
                PROFİL: {cinsiyet}, {yas} yaşında, {burc} burcu, Hobi: {hobi}, Takım: {takim}
                ÖZEL NOT: ""{kisiselNot}"" (Varsa buna öncelik ver)

                {trendTalimati}
                
                GÖREV: Cevabı SADECE geçerli bir JSON formatında ver.
                JSON FORMATI:
                [
                    {{ ""UrunAdi"": ""..."", ""Fiyat"": ""..."", ""Aciklama"": ""..."" }},
                    {{ ""UrunAdi"": ""..."", ""Fiyat"": ""..."", ""Aciklama"": ""..."" }},
                    {{ ""UrunAdi"": ""..."", ""Fiyat"": ""..."", ""Aciklama"": ""..."" }}
                ]
                Açıklamalar samimi ve ikna edici olsun. Markdown (```json) kullanma.";

            var requestBody = new
            {
                contents = new[] { new { parts = new[] { new { text = prompt } } } }
            };

            var jsonContent = new StringContent(JsonConvert.SerializeObject(requestBody), Encoding.UTF8, "application/json");

            try 
            {
                var response = await _httpClient.PostAsync(url, jsonContent);
                var responseString = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    ViewBag.Hata = $"Hata: {response.StatusCode} - {responseString}";
                    return View(new List<HediyeOneri>());
                }

                dynamic googleResponse = JsonConvert.DeserializeObject(responseString);

                if (googleResponse.candidates == null)
                {
                     ViewBag.Hata = "Yapay zeka cevap veremedi.";
                     return View(new List<HediyeOneri>());
                }

                string aiText = googleResponse.candidates[0].content.parts[0].text;
                aiText = JsonTemizle(aiText);

                var oneriler = JsonConvert.DeserializeObject<List<HediyeOneri>>(aiText);
                return View(oneriler);
            }
            catch (Exception ex)
            {
                ViewBag.Hata = "Sistem Hatası: " + ex.Message;
                return View(new List<HediyeOneri>());
            }
        }

        [HttpPost]
        public async Task<JsonResult> NotYazdir(string urunAdi, string cinsiyet, string hobi, string kisiselNot, string notTonu)
        {
            string apiKey = _configuration["Gemini:ApiKey"];
            
            // 🔥 BURAYI DA GÜNCELLEDİK: gemini-2.5-flash-lite
            string url = $"[https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash-lite:generateContent?key=](https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash-lite:generateContent?key=){apiKey}";

            var prompt = $@"
                Sen yaratıcı bir hediye notu yazarısın.
                Aşağıdaki duruma uygun bir kart notu yaz.
                Hediye: {urunAdi}, Kime: {cinsiyet}, Hobisi: {hobi}
                Ton: {notTonu}
                Sadece not metnini döndür.";

            var requestBody = new { contents = new[] { new { parts = new[] { new { text = prompt } } } } };
            var jsonContent = new StringContent(JsonConvert.SerializeObject(requestBody), Encoding.UTF8, "application/json");

            try 
            {
                var response = await _httpClient.PostAsync(url, jsonContent);
                var responseString = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return Json(new { basari = false, mesaj = $"API Hatası: {response.StatusCode}" });
                }

                dynamic googleResponse = JsonConvert.DeserializeObject(responseString);
                string aiText = googleResponse.candidates[0].content.parts[0].text;
                return Json(new { basari = true, mesaj = aiText });
            }
            catch (Exception ex)
            {
                return Json(new { basari = false, mesaj = "Hata: " + ex.Message });
            }
        }

        private string JsonTemizle(string text)
        {
            if (string.IsNullOrEmpty(text)) return "[]";
            text = text.Replace("```json", "").Replace("```", "");
            int baslangic = text.IndexOf("[");
            int bitis = text.LastIndexOf("]");

            if (baslangic != -1 && bitis != -1 && bitis > baslangic)
            {
                return text.Substring(baslangic, bitis - baslangic + 1);
            }
            return text;
        }
    }
}
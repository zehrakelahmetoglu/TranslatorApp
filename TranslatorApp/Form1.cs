using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Newtonsoft.Json;

namespace TranslatorApp
{
    public partial class Form1 : Form
    {
        private static readonly HttpClient client = new HttpClient();

        // Dil listesi (ekleyebilirsin)
        private Dictionary<string, string> languages = new Dictionary<string, string>()
        {
            {"English", "en"},
            {"Turkish", "tr"},
            {"German", "de"},
            {"French", "fr"},
            {"Spanish", "es"},
            {"Italian", "it"},
            {"Portuguese", "pt"},
            {"Russian", "ru"},
            {"Japanese", "ja"},
            {"Chinese", "zh"}
        };

        public Form1()
        {
            InitializeComponent();
            // Form load event yerine burada doldurduk, ama Form1_Load da çağrılırsa problem olmaz
            PopulateLanguageCombos();
        }

        private void PopulateLanguageCombos()
        {
            cmbSourceLang.Items.Clear();
            cmbTargetLang.Items.Clear();

            foreach (var lang in languages.Keys)
            {
                cmbSourceLang.Items.Add(lang);
                cmbTargetLang.Items.Add(lang);
            }

            if (cmbSourceLang.Items.Count > 0) cmbSourceLang.SelectedIndex = 0;
            if (cmbTargetLang.Items.Count > 1) cmbTargetLang.SelectedIndex = 1;
        }

        // MyMemory ile çeviri (GET isteği)
        // Örnek endpoint:
        // https://api.mymemory.translated.net/get?q=Hello%20world!&langpair=en|tr
        public async Task<string> TranslateText(string text, string source, string target)
        {
            if (string.IsNullOrWhiteSpace(text))
                return string.Empty;

            // URL-encode
            string q = Uri.EscapeDataString(text);
            string langpair = $"{source}|{target}";

            string url = $"https://api.mymemory.translated.net/get?q={q}&langpair={langpair}";

            // İsteği gönder
            using (var request = new HttpRequestMessage(HttpMethod.Get, url))
            {
                request.Headers.Accept.Clear();
                request.Headers.Accept.Add(new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json"));

                var response = await client.SendAsync(request);
                response.EnsureSuccessStatusCode();

                string json = await response.Content.ReadAsStringAsync();

                // Basit objeyle parse edip translatedText'i alıyoruz
                try
                {
                    dynamic obj = JsonConvert.DeserializeObject(json);
                    // Öncelikle responseData.translatedText'e bak
                    string translated = obj?.responseData?.translatedText;
                    if (!string.IsNullOrEmpty(translated))
                        return translated;

                    // Fallback: matches[0].translation
                    if (obj?.matches != null && obj.matches.Count > 0)
                    {
                        string m = obj.matches[0].translation;
                        if (!string.IsNullOrEmpty(m)) return m;
                    }

                    return "Çeviri bulunamadı.";
                }
                catch (Exception ex)
                {
                    // JSON parse hatası olursa ham json'u döndürebiliriz (debug için)
                    return "Çeviri çözümlenirken hata: " + ex.Message;
                }
            }
        }

        private async void btnTranslate_Click(object sender, EventArgs e)
        {
            string inputText = txtInput.Text;
            if (string.IsNullOrWhiteSpace(inputText))
            {
                MessageBox.Show("Lütfen çevrilecek metni girin.");
                return;
            }

            string sourceKey = cmbSourceLang.SelectedItem?.ToString();
            string targetKey = cmbTargetLang.SelectedItem?.ToString();

            if (string.IsNullOrEmpty(sourceKey) || string.IsNullOrEmpty(targetKey))
            {
                MessageBox.Show("Lütfen kaynak ve hedef dili seçin.");
                return;
            }

            string sourceCode = languages[sourceKey];
            string targetCode = languages[targetKey];

            // Eğer kaynak dil auto olmasını istersen MyMemory 'auto' desteklemiyor; o yüzden seçimi zorunlu tutuyoruz.
            try
            {
                btnTranslate.Enabled = false;
                btnTranslate.Text = "Çeviriliyor...";
                string result = await TranslateText(inputText, sourceCode, targetCode);
                txtOutput.Text = result;
            }
            catch (HttpRequestException httpEx)
            {
                MessageBox.Show("İstek gönderilirken hata oluştu: " + httpEx.Message);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Çeviri sırasında bir hata oluştu: " + ex.Message);
            }
            finally
            {
                btnTranslate.Enabled = true;
                btnTranslate.Text = "Çevir";
            }
        }
    }
}

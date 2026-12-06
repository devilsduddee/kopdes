using UnityEngine;
using UnityEngine.UI;

namespace Apocalypse62.Enemy
{
    /// <summary>
    /// Mengendalikan HP Bar World-Space di atas kepala Zombie agar selalu menghadap kamera (billboard),
    /// berubah warna sesuai sisa HP, dan tersembunyi otomatis saat zombie mati.
    /// </summary>
    public class ZombieHealthBar : MonoBehaviour
    {
        [Header("Referensi UI")]
        [SerializeField] private Slider hpSlider;
        [SerializeField] private Image fillImage;

        [Header("Palet Status HP")]
        [SerializeField] private Color highColor = new Color(0.133f, 0.773f, 0.369f, 1f);
        [SerializeField] private Color midColor = new Color(0.918f, 0.702f, 0.031f, 1f);
        [SerializeField] private Color lowColor = new Color(0.937f, 0.267f, 0.267f, 1f);

        private Camera _mainCam;

        private void Awake()
        {
            _mainCam = Camera.main;
        }

        private void LateUpdate()
        {
            if (_mainCam == null) _mainCam = Camera.main;
            if (_mainCam == null) return;

            transform.rotation = _mainCam.transform.rotation;
        }

        /// <summary>
        /// Memperbarui nilai Slider & warna fill bar berdasarkan HP terkini.
        /// </summary>
        public void SetHealth(int currentHP, int maxHP)
        {
            int safeMax = Mathf.Max(1, maxHP);
            int clamped = Mathf.Clamp(currentHP, 0, safeMax);
            float ratio = (float)clamped / safeMax;

            if (hpSlider != null)
            {
                hpSlider.maxValue = safeMax;
                hpSlider.value = clamped;
            }

            if (fillImage != null)
            {
                if (ratio > 0.68f) fillImage.color = highColor;
                else if (ratio > 0.34f) fillImage.color = midColor;
                else fillImage.color = lowColor;
            }

            if (clamped <= 0)
            {
                Hide();
            }
            else if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }
        }

        /// <summary>
        /// Menyembunyikan HP bar saat zombie mati agar tidak melayang di atas mayat.
        /// </summary>
        public void Hide()
        {
            if (gameObject.activeSelf)
            {
                gameObject.SetActive(false);
            }
        }
    }
}

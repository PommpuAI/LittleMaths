using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using LeanTweenNew;

public class NumberIntroTemplate : BaseTemplate {
    [SerializeField] private TMP_Text    _numberText;
    [SerializeField] private TMP_Text    _wordText;
    [SerializeField] private TMP_Text    _funFactText;
    [SerializeField] private Image       _characterImage;
    [SerializeField] private Transform   _objectsContainer;
    [SerializeField] private GameObject  _objectPrefab;
    [SerializeField] private Button      _continueButton;

    private string _numberWord;

    protected override string GetVoicePrompt() =>
        _numberWord != null ? $"The number {_numberWord}!" : null;

    protected override void OnPopulate(JToken data) {
        var d = data.ToObject<NumberIntroData>();
        _numberWord = d.numberWord;

        _numberText.text  = d.number.ToString();
        _wordText.text    = d.numberWord;
        _funFactText.text = d.funFact;

        if (!string.IsNullOrEmpty(d.backgroundColor)) {
            var cam = Camera.main;
            if (cam != null) cam.backgroundColor = ParseColor(d.backgroundColor, cam.backgroundColor);
        }

        SpriteLoader.Load(d.characterSprite, s => {
            if (_characterImage != null) _characterImage.sprite = s;
        });

        foreach (var obj in d.objects) {
            var go  = Instantiate(_objectPrefab, _objectsContainer);
            BaseTemplate.EnableInstance(go);
            var img = go.GetComponent<Image>();
            SpriteLoader.Load(obj.sprite, s => { if (img != null) img.sprite = s; });
        }

        // Pop-in: scale 0 → 1.2 → 1.0
        _numberText.transform.localScale = Vector3.zero;
        LeanTween.scale(_numberText.gameObject, new Vector3(1.2f, 1.2f, 1.2f), 0.3f)
            .setEase(LeanTweenType.easeOutBack)
            .setOnComplete(() =>
                LeanTween.scale(_numberText.gameObject, Vector3.one, 0.1f));

        _continueButton.onClick.RemoveAllListeners();
        _continueButton.onClick.AddListener(() => Complete(true));
    }

    protected override int CalculateStars(bool _) => _meta != null ? _meta.starsAvailable : 3;
}

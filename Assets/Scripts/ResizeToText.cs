using TMPro;
using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(RectTransform))]
public class ResizeToText : MonoBehaviour
{
    [SerializeField] private TMP_Text _text;

    [Tooltip("Extra space around the text: X is left and right, Y is top and bottom")]
    [SerializeField] private Vector2 _padding = new Vector2(20f, 10f);

    [Tooltip("The text goes to a new line when it gets wider than this")]
    [SerializeField] private float _maxWidth = 600f;

    private RectTransform _rectTransform;

    private void LateUpdate()
    {
        if (_text == null)
        {
            return;
        }

        if (_rectTransform == null)
        {
            _rectTransform = (RectTransform)transform;
        }

        Vector2 textSize = _text.GetPreferredValues(_text.text, _maxWidth, 0f);
        float width = Mathf.Min(textSize.x, _maxWidth) + _padding.x * 2f;
        float height = textSize.y + _padding.y * 2f;

        _rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        _rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
    }

}
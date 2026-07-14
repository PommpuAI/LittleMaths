using LeanTweenNew;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class ButtonBounceAnimationScript : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    private Vector3 initialScale = Vector3.zero;
    bool FirstPoiinterDown = true;

    private int? tweenId1 = null;
    private int? tweenId2 = null;
    private int? tweenId3 = null;
    private LTDescr tween1 = null;
    private LTDescr tween2 = null;
    private LTDescr tween3 = null;
    private Sprite Pressed = null, UnPressed = null;
    private Button button;
    private bool canClick = true;

    // Drag tracking: a press that turns into a drag (e.g. scrolling a list of
    // buttons) must not fire onClick when the bounce tween completes.
    private PointerEventData _pressEvent;
    private bool _draggedDuringPress;

    public UnityEvent OnClickWithoutAnimation;

    [SerializeField]
    private bool IsMuted;
    private void Start()
    {
        try
        {
            button = GetComponent<Button>();

        }
        catch (System.Exception ex)
        {
Debug.LogWarning("Exception in ButtonBounceAnimationScript : " + ex.Message);
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        try
        {
            if (button == null)
                return;

            // Check with SafeButtonClickManager to prevent multiple clicks
            if (!SafeButtonClickManager.Instance.CanProcessClick(button))
            {
                Debug.Log("[ButtonBounceAnimationScript] Click blocked by SafeButtonClickManager");
                return;
            }

            if (button.interactable && canClick)
            {
                _pressEvent = eventData;
                _draggedDuringPress = false;
                try
                {
                    if (button.spriteState.pressedSprite != null)
                        Pressed = button.spriteState.pressedSprite;

                    if (button.image.sprite != null)
                        UnPressed = button.image?.sprite;

                    button.enabled = false;
                    OnClickWithoutAnimation.Invoke();
                    OnClickButton();
                }
                catch (System.Exception ex)
                {
                    Debug.LogWarning("Exception in ButtonBounceAnimationScript : " + ex.Message);
                }

            }
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("Exception in ButtonBounceAnimationScript : " + ex.Message);
        }


    }

    public void OnPointerUp(PointerEventData eventData)
    {
        // Latch the drag state at release; _pressEvent is cleared so ButtonAction
        // reads this snapshot instead of an event that may be reused for a new gesture.
        _draggedDuringPress = eventData.dragging;
        _pressEvent = null;

        if (button == null)
            return;

        if (button.interactable)
        {
            canClick = false;
            if (tweenId3.HasValue) LeanTween.cancel(tweenId3.Value);
            try
            {
                tween3 = LeanTween.delayedCall(0.2f, () =>
                {
                    if (button != null)
                        button.enabled = true;
                    canClick = true;
                });
            }
            catch (System.Exception ex)
            {
                Debug.LogError(ex.Message);
            }

            tweenId3 = tween3.id;
        }

    }

    public void OnClickButton()
    {
        canClick = false;
        if (Pressed != null)
        {
            button.image.sprite = Pressed;
        }
        Button currentButton = null;
        currentButton = GetComponent<Button>();
        if (currentButton != null)
        {
            if (!currentButton.interactable)
                return;
        }
        if (FirstPoiinterDown)
        {
            FirstPoiinterDown = false;
            initialScale = transform.localScale;
        }
        try
        {
             if (!IsMuted)
                AudioManager.instance.PlayButtonPress();
        }
        catch (System.Exception ex)
        {
            Debug.Log("No skidos Audio here");
        }

        if (tweenId1.HasValue) LeanTween.cancel(tweenId1.Value);
        if (tweenId2.HasValue)
        {
            LeanTween.cancel(tweenId2.Value);
            transform.localScale = new Vector3(initialScale.x, initialScale.y, initialScale.z);
        }
        tween1 = LeanTween.scale(gameObject, new Vector3(initialScale.x * 0.8f, initialScale.y * 0.8f, initialScale.z * 0.8f), 0.1f);
        tween2 = LeanTween.scale(gameObject, new Vector3(initialScale.x, initialScale.y, initialScale.z), 0.2f).setEase(LeanTweenType.easeOutBack).setDelay(0.1f).setOnComplete(ButtonAction);
        tweenId1 = tween1.id;
        tweenId2 = tween2.id;
    }

    private void ButtonAction()
    {
        if (button.image != null)
        {
            button.image.sprite = UnPressed;
        }

        // If the press became a drag (pointer still down and dragging, or it was
        // dragging when released), the user was scrolling — swallow the click.
        bool dragged = _pressEvent != null ? _pressEvent.dragging : _draggedDuringPress;
        if (dragged)
        {
            button.enabled = true;
            canClick = true;
            return;
        }

        button.onClick.Invoke();
    }

}
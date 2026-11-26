//using System.Collections;
//using System.Collections.Generic;
//using UnityEngine;
//using UnityEngine.EventSystems;

//public class DynamicJoystick : Joystick
//{
//    public float MoveThreshold { get { return moveThreshold; } set { moveThreshold = Mathf.Abs(value); } }

//    [SerializeField] private float moveThreshold = 1;

//    protected override void Start()
//    {
//        MoveThreshold = moveThreshold;
//        base.Start();
//        background.gameObject.SetActive(false);
//    }

//    public override void OnPointerDown(PointerEventData eventData)
//    {
//        background.anchoredPosition = ScreenPointToAnchoredPosition(eventData.position);
//        background.gameObject.SetActive(true);
//        base.OnPointerDown(eventData);
//    }

//    public override void OnPointerUp(PointerEventData eventData)
//    {
//        background.gameObject.SetActive(false);
//        base.OnPointerUp(eventData);
//    }

//    protected override void HandleInput(float magnitude, Vector2 normalised, Vector2 radius, Camera cam)
//    {
//        if (magnitude > moveThreshold)
//        {
//            Vector2 difference = normalised * (magnitude - moveThreshold) * radius;
//            background.anchoredPosition += difference;
//        }
//        base.HandleInput(magnitude, normalised, radius, cam);
//    }
//}



using UnityEngine;
using UnityEngine.EventSystems;

public class DynamicJoystick : Joystick
{
    [Header("Floating Controls")]
    [SerializeField] private float moveThreshold = 60f;
    public float maxFloatingDistance = 100f;

    private Vector2 pointerDownCenter;

    protected override void Start()
    {
        MoveThreshold = moveThreshold;
        base.Start();

        background.gameObject.SetActive(true);
    }

    public float MoveThreshold
    {
        get { return moveThreshold; }
        set { moveThreshold = Mathf.Abs(value); }
    }

    public override void OnPointerDown(PointerEventData eventData)
    {
        pointerDownCenter =
            ScreenPointToAnchoredPosition(eventData.position);

        background.anchoredPosition = pointerDownCenter;
        background.gameObject.SetActive(true);

        base.OnPointerDown(eventData);
    }

    public override void OnPointerUp(PointerEventData eventData)
    {
        base.OnPointerUp(eventData);

        background.gameObject.SetActive(true);
    }

    protected override void HandleInput(
        float magnitude,
        Vector2 normalised,
        Vector2 radius,
        Camera cam)
    {
        if (magnitude > moveThreshold)
        {
            Vector2 difference =
                normalised * (magnitude - moveThreshold) * radius;

            Vector2 currentOffset =
                background.anchoredPosition -
                pointerDownCenter;

            Vector2 newOffset = currentOffset + difference;

            // Limit maximum floating distance.
            newOffset = Vector2.ClampMagnitude(
                newOffset,
                maxFloatingDistance
            );

            background.anchoredPosition =
                pointerDownCenter + newOffset;
        }

        base.HandleInput(
            magnitude,
            normalised,
            radius,
            cam
        );
    }
}

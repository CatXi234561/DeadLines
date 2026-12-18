using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public sealed class DrawerCombinationLock : MonoBehaviour
{
    [SerializeField] private Transform drawer;
    [SerializeField] private Vector3 drawerOpenOffset = new Vector3(0f, 0f, 0.28f);
    [SerializeField, Min(0.01f)] private float drawerSpeed = 0.35f;
    [SerializeField, Range(0, 9)] private int leftDigit = 3;
    [SerializeField, Range(0, 9)] private int middleDigit = 2;
    [SerializeField, Range(0, 9)] private int rightDigit = 2;

    [Header("Lock face")]
    [SerializeField] private Material housingMaterial;
    [SerializeField] private Material buttonMaterial;
    [SerializeField] private TMP_FontAsset digitFont;

    private static readonly Color HoverColor = new Color(1f, 0.8f, 0.35f);
    private static readonly Color UnlockedColor = new Color(0.35f, 1f, 0.5f);
    private readonly int[] digits = new int[3];
    private readonly TextMeshPro[] labels = new TextMeshPro[3];
    private Vector3 openPosition;
    private bool unlocked;

    private void Awake()
    {
        openPosition = drawer.localPosition + drawerOpenOffset;
        var housing = GameObject.CreatePrimitive(PrimitiveType.Cube);
        housing.name = "Lock Housing";
        housing.GetComponent<BoxCollider>().enabled = false;
        housing.GetComponent<Renderer>().sharedMaterial = housingMaterial;
        housing.transform.SetParent(transform, false);
        housing.transform.localScale = new Vector3(0.15f, 0.061f, 0.022f);

        for (int i = 0; i < digits.Length; i++)
            CreateDigit(i);
    }

    private void CreateDigit(int index)
    {
        var button = new GameObject($"Digit {index + 1}");
        button.SetActive(false);
        button.transform.SetParent(transform, false);
        // Viewed from the front (+Z), the player's right points along local -X.
        button.transform.localPosition = new Vector3((1 - index) * 0.046f, 0f, 0.016f);

        var face = GameObject.CreatePrimitive(PrimitiveType.Cube);
        face.name = "Face";
        face.transform.SetParent(button.transform, false);
        face.transform.localScale = new Vector3(0.04f, 0.046f, 0.014f);
        face.GetComponent<Renderer>().sharedMaterial = buttonMaterial;
        var collider = face.GetComponent<BoxCollider>();

        var label = new GameObject("Number", typeof(RectTransform), typeof(TextMeshPro));
        label.transform.SetParent(button.transform, false);
        label.transform.SetLocalPositionAndRotation(new Vector3(0f, 0f, 0.0075f), Quaternion.Euler(0f, 180f, 0f));
        var text = label.GetComponent<TextMeshPro>();
        text.font = digitFont;
        text.fontSize = 0.34f;
        text.alignment = TextAlignmentOptions.Center;
        text.text = "0";
        text.rectTransform.sizeDelta = new Vector2(0.04f, 0.046f);
        labels[index] = text;

        var digit = button.AddComponent<XRSimpleInteractable>();
        digit.colliders.Add(collider);
        var pokeFilter = button.AddComponent<XRPokeFilter>();
        pokeFilter.pokeInteractable = digit;
        pokeFilter.pokeCollider = collider;
        pokeFilter.pokeConfiguration = new PokeThresholdDatumProperty(new PokeThresholdData
        {
            pokeDirection = PokeAxis.NegativeZ,
            pokeAngleThreshold = 70f,
        });

        digit.selectEntered.AddListener(_ => AdvanceDigit(index));
        digit.hoverEntered.AddListener(_ => SetHoverColor(index, true));
        digit.lastHoverExited.AddListener(_ => SetHoverColor(index, false));
        button.SetActive(true);
    }

    private void SetHoverColor(int index, bool hovered)
    {
        if (!unlocked)
            labels[index].color = hovered ? HoverColor : Color.white;
    }

    private void AdvanceDigit(int index)
    {
        if (unlocked)
            return;

        digits[index] = (digits[index] + 1) % 10;
        labels[index].text = digits[index].ToString();
        if (digits[0] != leftDigit || digits[1] != middleDigit || digits[2] != rightDigit)
            return;

        unlocked = true;
        foreach (var label in labels)
            label.color = UnlockedColor;
        GameManager.Instance?.Progress?.MarkPuzzleSolved(nameof(DrawerCombinationLock));
    }

    private void Update()
    {
        if (unlocked && drawer.localPosition != openPosition)
            drawer.localPosition = Vector3.MoveTowards(drawer.localPosition, openPosition, drawerSpeed * Time.deltaTime);
    }
}

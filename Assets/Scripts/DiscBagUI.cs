using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Put this on the Bag panel's root GameObject (start it inactive in the scene). Wire the
// ThrowCanvas "Bag" button's OnClick() to Toggle(). Disc rows are generated at runtime from
// PlayerDiscBag.ownedDiscs, so the panel itself only needs one prefab assigned, not one
// button per disc hand-placed in the scene.
//
// Every serialized field below is optional: whatever is left unassigned gets built in code
// the first time the panel opens (see EnsureBuilt). That keeps the bag working before any of
// it has been laid out by hand, and lets you replace the generated pieces one at a time
// later - assign discButtonPrefab to style the rows, or buttonContainer to place them.
public class DiscBagUI : MonoBehaviour
{
    public PlayerDiscBag bag;
    public Transform buttonContainer;    // e.g. a panel with a Vertical or Grid Layout Group
    public GameObject discButtonPrefab;  // prefab carrying a DiscBagButton

    [Header("Generated panel look (ignored once buttonContainer is assigned by hand)")]
    public Color panelColor = new Color(0.07f, 0.09f, 0.12f, 0.94f);
    public Color rowColor = new Color(1f, 1f, 1f, 0.10f);
    public Color selectedRowColor = new Color(0.25f, 0.65f, 1f, 0.55f);
    public float rowHeight = 56f;

    private readonly List<DiscBagButton> _rows = new List<DiscBagButton>();
    private bool _built;

    public bool IsOpen => gameObject.activeSelf;

    void Awake()
    {
        ResolveBag();
    }

    // What the Bag button calls. Pressing Bag a second time puts the panel away again
    // rather than leaving the player stuck with no way back to the throw controls.
    public void Toggle()
    {
        if (IsOpen) Close();
        else Open();
    }

    public void Open()
    {
        gameObject.SetActive(true);
        EnsureBuilt();
        Rebuild();
    }

    public void Close()
    {
        gameObject.SetActive(false);
    }

    private void ResolveBag()
    {
        if (bag != null) return;

        // The bag component can sit anywhere in the scene (it currently rides on the Bag
        // button itself), and this panel is inactive at startup, so search inactive objects
        // too rather than relying on the Inspector reference having been filled in.
        bag = FindFirstObjectByType<PlayerDiscBag>(FindObjectsInactive.Include);
        if (bag == null)
        {
            Debug.LogWarning("DiscBagUI: no PlayerDiscBag in the scene - the bag panel will be empty.", this);
        }
    }

    private void Rebuild()
    {
        ResolveBag();
        if (buttonContainer == null) return;

        // Detach before destroying: Destroy() only takes effect at the end of the frame, so
        // without this the old rows are still parented to the container while the new ones
        // are added, and the layout group lays out both sets at once.
        for (int i = buttonContainer.childCount - 1; i >= 0; i--)
        {
            Transform child = buttonContainer.GetChild(i);
            child.SetParent(null, false);
            Destroy(child.gameObject);
        }
        _rows.Clear();

        if (bag == null) return;

        foreach (DiscDefinition disc in bag.ownedDiscs)
        {
            if (disc == null) continue;  // an empty slot in the list must not kill the panel

            GameObject btnObj = discButtonPrefab != null
                ? Instantiate(discButtonPrefab, buttonContainer)
                : BuildRow();

            DiscBagButton btn = btnObj.GetComponent<DiscBagButton>();
            if (btn == null)
            {
                Debug.LogWarning("DiscBagUI: discButtonPrefab has no DiscBagButton component.", this);
                continue;
            }

            DiscDefinition captured = disc;
            btn.Setup(captured, () => OnDiscPicked(captured));
            _rows.Add(btn);
        }

        RefreshSelection();
    }

    private void OnDiscPicked(DiscDefinition disc)
    {
        if (bag != null) bag.Select(disc);
        RefreshSelection();
        Close();
    }

    private void RefreshSelection()
    {
        if (bag == null) return;

        DiscDefinition selected = bag.selectedDisc;
        foreach (DiscBagButton row in _rows)
        {
            if (row != null) row.SetSelected(row.Disc == selected, rowColor, selectedRowColor);
        }
    }

    // ---- runtime-generated panel -------------------------------------------------------
    // Only fills in the pieces that were not assigned in the Inspector.

    private void EnsureBuilt()
    {
        if (_built || buttonContainer != null) return;
        _built = true;

        RectTransform root = GetComponent<RectTransform>();
        if (root == null) root = gameObject.AddComponent<RectTransform>();
        Stretch(root);

        Image bg = GetComponent<Image>();
        if (bg == null) bg = gameObject.AddComponent<Image>();
        bg.color = panelColor;

        GameObject titleObj = NewUIObject("Title", root);
        TextMeshProUGUI title = titleObj.AddComponent<TextMeshProUGUI>();
        title.text = "Disc Bag";
        title.fontSize = 28f;
        title.alignment = TextAlignmentOptions.Center;
        RectTransform titleRt = titleObj.GetComponent<RectTransform>();
        titleRt.anchorMin = new Vector2(0.5f, 1f);
        titleRt.anchorMax = new Vector2(0.5f, 1f);
        titleRt.pivot = new Vector2(0.5f, 1f);
        titleRt.anchoredPosition = new Vector2(0f, -24f);
        titleRt.sizeDelta = new Vector2(400f, 40f);

        GameObject listObj = NewUIObject("DiscList", root);
        RectTransform listRt = listObj.GetComponent<RectTransform>();
        listRt.anchorMin = new Vector2(0.5f, 0.5f);
        listRt.anchorMax = new Vector2(0.5f, 0.5f);
        listRt.pivot = new Vector2(0.5f, 0.5f);
        listRt.anchoredPosition = Vector2.zero;
        listRt.sizeDelta = new Vector2(420f, 400f);

        VerticalLayoutGroup layout = listObj.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 8f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        layout.childAlignment = TextAnchor.UpperCenter;

        ContentSizeFitter fitter = listObj.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        buttonContainer = listRt;

        GameObject closeObj = NewUIObject("CloseBTN", root);
        RectTransform closeRt = closeObj.GetComponent<RectTransform>();
        closeRt.anchorMin = new Vector2(0.5f, 0f);
        closeRt.anchorMax = new Vector2(0.5f, 0f);
        closeRt.pivot = new Vector2(0.5f, 0f);
        closeRt.anchoredPosition = new Vector2(0f, 28f);
        closeRt.sizeDelta = new Vector2(160f, 40f);
        Image closeBg = closeObj.AddComponent<Image>();
        closeBg.color = rowColor;
        Button closeBtn = closeObj.AddComponent<Button>();
        closeBtn.targetGraphic = closeBg;
        closeBtn.onClick.AddListener(Close);

        GameObject closeLabelObj = NewUIObject("Text", closeRt);
        TextMeshProUGUI closeLabel = closeLabelObj.AddComponent<TextMeshProUGUI>();
        closeLabel.text = "Close";
        closeLabel.fontSize = 20f;
        closeLabel.alignment = TextAlignmentOptions.Center;
        Stretch(closeLabelObj.GetComponent<RectTransform>());
    }

    private GameObject BuildRow()
    {
        GameObject row = NewUIObject("DiscRow", buttonContainer);

        LayoutElement le = row.AddComponent<LayoutElement>();
        le.minHeight = rowHeight;
        le.preferredHeight = rowHeight;

        Image rowBg = row.AddComponent<Image>();
        rowBg.color = rowColor;

        Button button = row.AddComponent<Button>();
        button.targetGraphic = rowBg;

        GameObject iconObj = NewUIObject("Icon", row.transform);
        Image icon = iconObj.AddComponent<Image>();
        icon.preserveAspect = true;
        RectTransform iconRt = iconObj.GetComponent<RectTransform>();
        iconRt.anchorMin = new Vector2(0f, 0.5f);
        iconRt.anchorMax = new Vector2(0f, 0.5f);
        iconRt.pivot = new Vector2(0f, 0.5f);
        iconRt.anchoredPosition = new Vector2(10f, 0f);
        iconRt.sizeDelta = new Vector2(rowHeight - 12f, rowHeight - 12f);

        GameObject labelObj = NewUIObject("Name", row.transform);
        TextMeshProUGUI label = labelObj.AddComponent<TextMeshProUGUI>();
        label.fontSize = 22f;
        label.alignment = TextAlignmentOptions.Left;
        RectTransform labelRt = labelObj.GetComponent<RectTransform>();
        Stretch(labelRt);
        labelRt.offsetMin = new Vector2(rowHeight + 8f, 0f);
        labelRt.offsetMax = new Vector2(-12f, 0f);

        DiscBagButton bagButton = row.AddComponent<DiscBagButton>();
        bagButton.icon = icon;
        bagButton.nameLabel = label;
        bagButton.button = button;
        bagButton.background = rowBg;

        return row;
    }

    private static GameObject NewUIObject(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(parent, false);
        return go;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}

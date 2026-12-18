using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class PosterUVPuzzle : PuzzleBase
{
    [SerializeField] private SonicScrewdriverAssembly screwdriver;
    [SerializeField] private TextMeshPro clue;
    [SerializeField] private string codeToReveal;
    [SerializeField] private UnityEvent onCodeRevealed = new UnityEvent();

    public string RevealedCode => clue != null && clue.gameObject.activeInHierarchy
        ? codeToReveal : string.Empty;

    protected override void Awake()
    {
        base.Awake();
        if (clue == null)
            return;

        clue.gameObject.SetActive(false);
        clue.text = codeToReveal;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (clue != null)
            clue.gameObject.SetActive(false);
    }

    private void LateUpdate()
    {
        Interact();
    }

    public override void Interact()
    {
        if (!isActiveAndEnabled || clue == null || screwdriver == null)
            return;

        // World-space TMP text faces along its local negative Z axis.
        bool illuminated = screwdriver.Illuminates(clue.transform.position, -clue.transform.forward);
        if (illuminated == clue.gameObject.activeSelf)
            return;

        clue.gameObject.SetActive(illuminated);
        if (illuminated)
        {
            CompletePuzzle();
            onCodeRevealed.Invoke();
        }
    }
}

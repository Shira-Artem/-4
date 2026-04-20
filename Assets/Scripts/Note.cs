using UnityEngine;

public class Note : MonoBehaviour
{
    [Header("Data")]
    [SerializeField] private string noteTitle   = "Записка";
    [SerializeField, TextArea(3,10)] private string noteContent = "Текст...";

    [Header("Visual")]
    [SerializeField] private Renderer  objectRenderer;
    [SerializeField] private Material  highlightMaterial;

    private Material originalMat;
    private bool playerNear;
    private bool collected;

    void Awake()
    {
        if (objectRenderer == null) objectRenderer = GetComponentInChildren<Renderer>();
        if (objectRenderer != null) originalMat = objectRenderer.material;
    }

    void OnTriggerEnter(Collider other)
    {
        if (collected || !other.CompareTag("Player")) return;
        playerNear = true;
        Highlight(true);
    }

    void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        playerNear = false;
        Highlight(false);
    }

    void Update()
    {
        if (!collected && playerNear && Input.GetKeyDown(KeyCode.E))
            Interact();
    }

    void Interact()
    {
        collected = true;
        Highlight(false);
        var data = new NoteData(noteTitle, noteContent);

        NoteUI.Instance?.ShowNote(data);
        Inventory.Instance?.AddNote(data);
        QuestManager.Instance?.NoteCollected();

        gameObject.SetActive(false);
    }

    void Highlight(bool on)
    {
        if (objectRenderer == null || highlightMaterial == null) return;
        objectRenderer.material = on ? highlightMaterial : originalMat;
    }
}

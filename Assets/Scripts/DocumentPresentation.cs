using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum DocumentStyle { Plain, Handwritten, IncidentReport, EmployeeID, Email, ParticipantFile, ResearchLog, MaintenanceTag }

// Presents the original document and its handwritten annotations separately.
public class DocumentPresentation : MonoBehaviour
{
    [SerializeField] RectTransform paper;
    [SerializeField] RectTransform paperShadow;
    [SerializeField] Image paperImage;
    [SerializeField] TMP_Text heading;
    [SerializeField] TMP_Text title;
    [SerializeField] TMP_Text body;
    [SerializeField] TMP_Text annotation;
    [SerializeField] TMP_Text stamp;
    [SerializeField] TMP_Text footer;
    [SerializeField] GameObject divider;
    [SerializeField] GameObject tape;
    [SerializeField] TMP_FontAsset printFont;
    [SerializeField] TMP_FontAsset handwritingFont;

    public DocumentStyle CurrentStyle { get; private set; }

    public void Apply(DocumentStyle style, string name, string content, string handwriting)
    {
        CurrentStyle = style;
        bool handwritten = style == DocumentStyle.Handwritten;
        bool card = style == DocumentStyle.EmployeeID || style == DocumentStyle.MaintenanceTag;
        bool annotated = !string.IsNullOrWhiteSpace(handwriting);
        paper.sizeDelta = handwritten ? new Vector2(660, 660) : card ? new Vector2(680, 700) : new Vector2(680, 880);
        paper.anchoredPosition = new Vector2(0, 50);
        paper.localRotation = Quaternion.Euler(0, 0, handwritten ? -1.2f : 0);
        paperShadow.sizeDelta = paper.sizeDelta;
        paperShadow.anchoredPosition = paper.anchoredPosition + new Vector2(9, -11);
        paperShadow.localRotation = paper.localRotation;
        paperImage.color = handwritten ? new Color(1f, .95f, .70f) :
            style == DocumentStyle.EmployeeID ? new Color(.93f, .95f, .94f) :
            style == DocumentStyle.MaintenanceTag ? new Color(.95f, .92f, .82f) : new Color(.98f, .976f, .95f);

        title.text = name;
        body.text = content;
        annotation.text = handwriting;
        title.font = body.font = handwritten ? handwritingFont : printFont;
        annotation.font = handwritingFont;
        title.fontStyle = handwritten ? FontStyles.Normal : FontStyles.Bold;
        body.fontStyle = FontStyles.Normal;
        title.color = body.color = handwritten ? new Color(.10f, .17f, .26f) : new Color(.12f, .13f, .14f);
        annotation.color = new Color(.10f, .22f, .36f);
        title.enableAutoSizing = body.enableAutoSizing = annotation.enableAutoSizing = true;
        title.fontSizeMin = handwritten ? 36 : 26; title.fontSizeMax = handwritten ? 46 : 34;
        body.fontSizeMin = handwritten ? 29 : 18; body.fontSizeMax = handwritten ? 36 : 22;
        annotation.fontSizeMin = 23; annotation.fontSizeMax = 29;
        body.lineSpacing = handwritten ? 4 : 3;
        annotation.lineSpacing = 1;
        body.alignment = annotation.alignment = TextAlignmentOptions.TopLeft;
        title.alignment = TextAlignmentOptions.MidlineLeft;
        annotation.gameObject.SetActive(annotated);
        annotation.rectTransform.localRotation = Quaternion.Euler(0, 0, -1.5f);
        heading.gameObject.SetActive(!handwritten);
        divider.SetActive(!handwritten);
        tape.SetActive(handwritten);
        stamp.gameObject.SetActive(style == DocumentStyle.IncidentReport || style == DocumentStyle.ParticipantFile);
        footer.gameObject.SetActive(!handwritten);

        if (handwritten)
        {
            Place(title, 0, 238, 540, 82);
            Place(body, -4, 73, 540, 230);
            Place(annotation, 8, -156, 520, 190);
            return;
        }

        float top = paper.sizeDelta.y * .5f;
        Place(heading, 0, top - 50, 560, 26);
        Place(title, 0, top - 108, 560, 62);
        var rule = (RectTransform)divider.transform;
        rule.anchoredPosition = new Vector2(0, top - 152); rule.sizeDelta = new Vector2(560, 1);
        Place(stamp, 205, top - 46, 150, 28);
        stamp.rectTransform.localRotation = Quaternion.Euler(0, 0, -5);
        stamp.text = style == DocumentStyle.IncidentReport ? "ARCHIVED" : "RESTRICTED";
        Place(footer, 0, -top + 34, 560, 22);
        float bodyHeight = annotated ? (card ? 220 : 430) : (card ? 410 : 620);
        Place(body, 0, top - 177 - bodyHeight * .5f, 560, bodyHeight);
        Place(annotation, 5, card ? -174 : -277, 540, card ? 210 : 190);

        switch (style)
        {
            case DocumentStyle.IncidentReport: heading.text = "CORPORATE SECURITY / INCIDENT RECORD"; footer.text = "Security archive  /  Internal distribution only"; break;
            case DocumentStyle.EmployeeID: heading.text = "PRODUCTIVITY RESEARCH / STAFF ACCESS"; footer.text = "Property of the company. Return to Security if found."; break;
            case DocumentStyle.Email: heading.text = "INTERNAL MAIL / PRINTED COPY"; footer.text = "Internal correspondence  /  Maintenance copy"; break;
            case DocumentStyle.ParticipantFile: heading.text = "PRODUCTIVITY RESEARCH / PARTICIPANT FILE"; footer.text = "Restricted personnel record  /  Do not circulate"; break;
            case DocumentStyle.ResearchLog: heading.text = "PRODUCTIVITY RESEARCH / LABORATORY RECORD"; footer.text = "Night Program  /  Management and research personnel only"; break;
            case DocumentStyle.MaintenanceTag: heading.text = "FACILITIES / KEY CONTROL"; footer.text = "Maintenance master  /  Keep with key"; break;
            default: heading.text = "INTERNAL DOCUMENT"; footer.text = "Office records"; break;
        }
    }

    static void Place(TMP_Text text, float x, float y, float width, float height)
    {
        var rect = text.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
    }
}

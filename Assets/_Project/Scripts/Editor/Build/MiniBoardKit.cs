using CaseDoku.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static UiKit;

// Small boards drawn to explain one rule (S05 How to play, S15 Tutorial): real floors, people and furniture, red X's
// and green ticks. One floor key per cell; a different key on the other side of a line means a wall.
public sealed class MiniBoard
{
    public readonly RectTransform Cells;
    public readonly float Cs; // cell size

    private MiniBoard(RectTransform cells, float cs)
    {
        Cells = cells;
        Cs = cs;
    }

    public static MiniBoard Draw(Transform parent, float x, float y, float size, params string[] rows)
    {
        int n = rows.Length;
        float pad = Mathf.Max(6f, size * 0.024f);
        Image frame = AddImage("Board", parent, T.colors.ink, T.Ui("round_white"));
        Place(frame, x, y, size, size);
        RectTransform cells = AddRect("Cells" + n, frame.transform);
        Stretch(cells, pad, pad, pad, pad);
        float cs = (size - 2 * pad) / n;
        for (int r = 0; r < n; r++)
            for (int c = 0; c < n; c++)
            {
                Image floor = AddImage($"Cell{r}{c}", cells, Color.white, T.Floor(rows[r][c].ToString()));
                Place(floor, c * cs, r * cs, cs, cs);
            }
        Color grid = T.colors.ink;
        grid.a = 0.18f;
        float wall = Mathf.Max(6f, cs * 0.06f);
        for (int i = 1; i < n; i++)
            for (int k = 0; k < n; k++)
            {
                bool wallV = rows[k][i - 1] != rows[k][i]; // between column i-1 and i, row k
                float vw = wallV ? wall : 2;
                Place(AddImage("V", cells, wallV ? T.colors.ink : grid), i * cs - vw / 2, k * cs, vw, cs);
                bool wallH = rows[i - 1][k] != rows[i][k]; // between row i-1 and i, column k
                float hw = wallH ? wall : 2;
                Place(AddImage("H", cells, wallH ? T.colors.ink : grid), k * cs, i * cs - hw / 2, cs, hw);
            }
        return new MiniBoard(cells, cs);
    }

    public MiniBoard Person(int r, int c, string id)
    {
        Image face = AddImage("Person", Cells, Color.white, T.Character(id));
        face.preserveAspect = true;
        Place(face, c * Cs + Cs * 0.1f, r * Cs + Cs * 0.08f, Cs * 0.8f, Cs * 0.84f);
        return this;
    }

    public MiniBoard Item(int r, int c, string id)
    {
        Image item = AddImage("Item", Cells, Color.white, T.Item(id));
        item.preserveAspect = true;
        Place(item, c * Cs + Cs * 0.12f, r * Cs + Cs * 0.12f, Cs * 0.76f, Cs * 0.76f);
        return this;
    }

    public MiniBoard Cross(params (int r, int c)[] cells)
    {
        float s = Cs * 0.42f;
        foreach ((int r, int c) in cells)
        {
            Image x = AddImage("X", Cells, T.colors.accent, T.Icon("xmark"));
            x.preserveAspect = true;
            Place(x, c * Cs + (Cs - s) / 2, r * Cs + (Cs - s) / 2, s, s);
        }
        return this;
    }

    public MiniBoard Tick(params (int r, int c)[] cells)
    {
        float s = Cs * 0.5f;
        foreach ((int r, int c) in cells)
        {
            Image circle = AddImage("Tick", Cells, T.colors.green, T.Ui("circle_white"));
            Place(circle, c * Cs + (Cs - s) / 2, r * Cs + (Cs - s) / 2, s, s);
            Image icon = AddImage("Icon", circle.transform, Color.white, T.Icon("check"));
            Stretch(icon.rectTransform, s * 0.2f, s * 0.2f, s * 0.2f, s * 0.2f);
        }
        return this;
    }

    public MiniBoard MurdererTag(int r, int c)
    {
        float h = Mathf.Max(24f, Cs * 0.22f);
        Image tag = AddImage("MurdererTag", Cells, T.colors.accent, T.Ui("round_white"));
        Place(tag, c * Cs - Cs * 0.25f, r * Cs + Cs * 0.86f, Cs * 1.5f, h);
        TextMeshProUGUI label = AddText("Label", tag.transform, FontRole.Label, h * 0.72f, Color.white, TextAlignmentOptions.Center, "result.murderer_tag");
        AutoSize(label, 10, h * 0.72f);
        Stretch(label.rectTransform, 4, 0, 4, 0);
        return this;
    }

    // One furniture tile: the object on a parlor floor, maybe a person on it, a tick or an X in the corner, and a
    // caption under it.
    public static void Furniture(Transform parent, float x, float y, float s, string item, string person, bool ok,
        string captionKey, float captionSize = 26)
    {
        Image frame = AddImage("Tile", parent, T.colors.ink, T.Ui("round_white"));
        Place(frame, x, y, s, s);
        float pad = s * 0.033f;
        Image floor = AddImage("Floor", frame.transform, Color.white, T.Floor("P"));
        Stretch(floor.rectTransform, pad, pad, pad, pad);
        Image obj = AddImage("Item", frame.transform, Color.white, T.Item(item));
        obj.preserveAspect = true;
        Stretch(obj.rectTransform, s * 0.093f, s * 0.093f, s * 0.093f, s * 0.093f);
        if (person != null)
        {
            Image face = AddImage("Person", frame.transform, Color.white, T.Character(person));
            face.preserveAspect = true;
            Stretch(face.rectTransform, s * 0.2f, s * 0.16f, s * 0.2f, s * 0.08f);
        }
        float b = s * 0.33f;
        Image badge = AddImage("Badge", frame.transform, ok ? T.colors.green : T.colors.accent, T.Ui("circle_white"));
        Place(badge, s - b * 0.8f, s - b * 0.8f, b, b);
        Image mark = AddImage("Icon", badge.transform, Color.white, T.Icon(ok ? "check" : "close"));
        Stretch(mark.rectTransform, b * 0.22f, b * 0.22f, b * 0.22f, b * 0.22f);
        TextMeshProUGUI caption = AddText("Caption", parent, FontRole.BodyBold, captionSize, T.colors.ink, TextAlignmentOptions.Top, captionKey);
        AutoSize(caption, 18, captionSize);
        Place(caption, x - 40, y + s + 10, s + 80, captionSize + 12);
    }
}

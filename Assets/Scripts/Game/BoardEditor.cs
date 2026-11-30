using System;
using System.Collections.Generic;
using Chess2.Core;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Редактор позиций поверх доски партии: выбираешь фигуру в палитре и нажимаешь на клетки
/// (та же фигура на клетке — убрать). Потом «С ботом» или «Вдвоём» — партия с этой позиции.
/// ПК: палитра справа от доски, кнопки слева. Телефон: палитра и кнопки под доской.
/// Проверку позиции делает ядро (PositionEditor.Problem).
/// </summary>
public class BoardEditor : MonoBehaviour
{
    private static readonly PieceType[] Palette =
    {
        PieceType.King, PieceType.Queen, PieceType.Rook, PieceType.Bishop, PieceType.Knight, PieceType.Pawn
    };

    private static readonly Color Normal = new Color32(16, 36, 48, 220);
    private static readonly Color Chosen = new Color32(200, 160, 60, 255);

    /// <summary>Начать партию с позиции: (позиция, true — с ботом, false — вдвоём).</summary>
    public event Action<GameState, bool> Play;

    public bool Active => gameObject.activeSelf;

    private Board mBoard;
    private PieceManager mPieces;
    private GameState mDraft;
    private Side mBrushSide = Side.White;
    private PieceType mBrush = PieceType.Pawn; // None — ластик
    private readonly List<(Image back, Side side, PieceType type)> mPaletteButtons = new List<(Image, Side, PieceType)>();
    private MenuButton mSideButton, mModeButton;
    private Text mProblem;

    public static BoardEditor Create(RectTransform safe, Board board, PieceManager pieces)
    {
        RectTransform root = UiKit.Stretch(UiKit.CreateUi("Position Editor", safe));
        var ed = root.gameObject.AddComponent<BoardEditor>();
        ed.mBoard = board;
        ed.mPieces = pieces;
        ed.Build(root);
        root.gameObject.SetActive(false);
        return ed;
    }

    /// <summary>Открыть редактор: начальная расстановка, правила — из настроек («Корона» или «Хаос»).</summary>
    public void Open()
    {
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        mDraft = GameState.CreateStandard(Rules(), seed: Environment.TickCount);
        mBoard.SetFlipped(false);
        mBoard.SetLastMove(null);
        Redraw();
    }

    public void Close()
    {
        gameObject.SetActive(false);
        mDraft = null;
    }

    /// <summary>Клик по клетке: поставить выбранную фигуру; та же фигура уже стоит — убрать.</summary>
    public void OnSquare(int sq)
    {
        if (mDraft == null)
            return;
        Piece p = mDraft.Cells[sq];
        bool same = !p.IsEmpty && p.Type == mBrush && p.Side == mBrushSide;
        PositionEditor.Set(mDraft, sq, mBrushSide, same ? PieceType.None : mBrush);
        SoundManager.Play(mBrush == PieceType.None || same ? "vanish" : "move", 0.6f);
        Redraw();
    }

    private static RuleSet Rules()
    {
        RuleSet r = AppSettings.BuildRules();
        r.RandomSetup = false; // расстановка своя
        return r;
    }

    private void Redraw()
    {
        mPieces.Clear();
        mPieces.Sync(mDraft, null);
        foreach (var b in mPaletteButtons)
            b.back.color = b.type == mBrush && (b.type == PieceType.None || b.side == mBrushSide) ? Chosen : Normal;
        mSideButton.SetText(mDraft.SideToMove == Side.White ? L.T("Ходят белые") : L.T("Ходят чёрные"));
        mModeButton.SetText(AppSettings.Mode == 0 ? L.T("Режим: Корона") : L.T("Режим: Хаос"));
        ShowInfo(null);
    }

    private static readonly Color HintColor = new Color(0.8f, 0.85f, 0.8f, 1f);
    private static readonly Color ProblemColor = new Color32(255, 150, 120, 255);

    /// <summary>problem = null — подсказка, как пользоваться; иначе — почему с позиции нельзя играть.</summary>
    private void ShowInfo(string problem)
    {
        mProblem.color = problem == null ? HintColor : ProblemColor;
        mProblem.text = problem ?? L.T("Выбери фигуру и нажимай на клетки. Та же фигура — убрать. С ботом ты играешь за тех, кто ходит первым.");
    }

    #region Интерфейс

    private void Build(RectTransform root)
    {
        bool portrait = Platform.Portrait;

        // Палитра: ряд белых, ряд чёрных, ластик.
        var palette = UiKit.CreateUi("Palette", root);
        float cell = portrait ? 104 : 84;
        float gap = 8;
        if (portrait)
        {
            palette.anchorMin = palette.anchorMax = palette.pivot = new Vector2(0.5f, 1);
            palette.anchoredPosition = new Vector2(0, -(GameManager.PortraitBoardBottom + 15));
            palette.sizeDelta = new Vector2(7 * (cell + gap), 2 * (cell + gap));
        }
        else
        {
            palette.anchoredPosition = new Vector2(400 + 40 + (2 * (cell + gap)) / 2, 60);
            palette.sizeDelta = new Vector2(2 * (cell + gap), 7 * (cell + gap));
        }
        for (int s = 0; s < 2; s++)
        {
            Side side = s == 0 ? Side.White : Side.Black;
            for (int i = 0; i < Palette.Length; i++)
                PaletteButton(palette, side, Palette[i], portrait ? i : s, portrait ? s : i, cell, gap);
        }
        // Ластик — в конце ряда/колонки белых.
        PaletteButton(palette, Side.White, PieceType.None, portrait ? 6 : 0, portrait ? 0 : 6, cell, gap);

        // Кнопки.
        var col = UiKit.CreateColumn("Controls", root, 12);
        if (portrait)
        {
            col.anchorMin = col.anchorMax = new Vector2(0.5f, 1);
            col.pivot = new Vector2(0.5f, 1);
            col.anchoredPosition = new Vector2(0, -(GameManager.PortraitBoardBottom + 15 + 2 * (cell + gap) + 16));
        }
        else
            col.anchoredPosition = new Vector2(-(400 + 40 + 150), 0);

        Vector2 size = portrait ? new Vector2(440, 70) : new Vector2(300, 64);
        RectTransform Row() => portrait ? UiKit.CreateRow("Row", col, 16) : col;
        RectTransform row = Row();
        mSideButton = UiKit.CreatePlateButton(row, "", size, () =>
        {
            mDraft.SideToMove = mDraft.SideToMove.Opponent();
            Redraw();
        }, 26);
        mModeButton = UiKit.CreatePlateButton(row, "", size, () =>
        {
            AppSettings.Mode = 1 - AppSettings.Mode;
            mDraft.Rules = Rules();
            Redraw();
        }, 26);
        row = Row();
        UiKit.CreatePlateButton(row, L.T("Как в начале"), size, () =>
        {
            Side toMove = mDraft.SideToMove;
            mDraft = GameState.CreateStandard(Rules(), seed: Environment.TickCount);
            mDraft.SideToMove = toMove;
            Redraw();
        }, 26);
        UiKit.CreatePlateButton(row, L.T("Очистить"), size, () =>
        {
            Side toMove = mDraft.SideToMove;
            mDraft = PositionEditor.Empty(Rules(), Environment.TickCount);
            mDraft.SideToMove = toMove;
            Redraw();
        }, 26);
        row = Row();
        UiKit.CreatePlateButton(row, L.T("С ботом"), size, () => TryPlay(true), 28);
        UiKit.CreatePlateButton(row, L.T("Вдвоём"), size, () => TryPlay(false), 28);

        mProblem = UiKit.CreateText("Info", root, "", 22, HintColor);
        mProblem.horizontalOverflow = HorizontalWrapMode.Wrap;
        mProblem.verticalOverflow = VerticalWrapMode.Overflow;
        var prt = (RectTransform)mProblem.transform;
        if (portrait)
        {
            prt.anchorMin = prt.anchorMax = prt.pivot = new Vector2(0.5f, 0);
            prt.anchoredPosition = new Vector2(0, 24);
            prt.sizeDelta = new Vector2(920, 96);
        }
        else
        {
            prt.anchoredPosition = new Vector2(-(400 + 40 + 150), -320);
            prt.sizeDelta = new Vector2(320, 160);
        }
    }

    private void PaletteButton(RectTransform palette, Side side, PieceType type, int x, int y, float cell, float gap)
    {
        var rt = UiKit.CreateUi(type == PieceType.None ? "Eraser" : side + " " + type, palette, typeof(Image), typeof(Button));
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = new Vector2(x * (cell + gap), -y * (cell + gap));
        rt.sizeDelta = new Vector2(cell, cell);
        var back = rt.GetComponent<Image>();
        back.color = Normal;

        if (type == PieceType.None)
        {
            var t = UiKit.CreateText("X", rt, "✕", (int)(cell * 0.55f), new Color32(255, 140, 120, 255));
            UiKit.Stretch((RectTransform)t.transform);
        }
        else
        {
            var icon = UiKit.CreateUi("Icon", rt, typeof(Image));
            UiKit.Stretch(icon);
            icon.offsetMin = new Vector2(6, 6);
            icon.offsetMax = new Vector2(-6, -6);
            var img = icon.GetComponent<Image>();
            img.sprite = mPieces.GetSprite(side, type);
            img.preserveAspect = true;
            img.raycastTarget = false;
        }

        rt.GetComponent<Button>().onClick.AddListener(() =>
        {
            mBrush = type;
            if (type != PieceType.None)
                mBrushSide = side;
            Redraw();
        });
        mPaletteButtons.Add((back, side, type));
    }

    private void TryPlay(bool vsBot)
    {
        string problem = PositionEditor.Problem(mDraft);
        if (problem != null)
        {
            ShowInfo(problem);
            SoundManager.Play("vanish", 0.6f);
            return;
        }
        Play?.Invoke(PositionEditor.ForPlay(mDraft), vsBot);
    }

    #endregion
}

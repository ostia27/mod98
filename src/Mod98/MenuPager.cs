using System;
using System.Collections.Generic;
using DesktopSurvivors.Behaviors;
using DesktopSurvivors.Behaviors.Graphics;
using DesktopSurvivors.Behaviors.UI;
using DesktopSurvivors.GameObjects;
using DesktopSurvivors.Managers;
using Microsoft.Xna.Framework;

namespace Mod98;

internal sealed class MenuPager
{
    private readonly UIButton previousButton;
    private readonly UIButton nextButton;
    private readonly Text pageText;
    private readonly Action<int>? onPageChanged;

    private List<List<GameObject>> pages = new();
    private int currentPage;

    internal int PageCount => pages.Count;

    internal int CurrentPage => currentPage;

    internal MenuPager(
        GameObject parent,
        UIWindow? ownerWindow,
        int previousX,
        int nextX,
        int y,
        int buttonWidth,
        Color textColor,
        Action<int>? onPageChanged = null)
    {
        this.onPageChanged = onPageChanged;

        int labelX = buttonWidth / 2;
        previousButton = UIManager.CreateButton("Previous", previousX, y, buttonWidth, 20, labelX, 5);
        previousButton.buttonText.Alignment = TextAlignment.Center;
        previousButton.ownerWindow = ownerWindow;
        previousButton.OnButtonClicked += OnPreviousClicked;
        parent.AddChild(previousButton.GameObject);
        previousButton.GameObject.Position = Vector2.Zero;

        nextButton = UIManager.CreateButton("Next", nextX, y, buttonWidth, 20, labelX, 5);
        nextButton.buttonText.Alignment = TextAlignment.Center;
        nextButton.ownerWindow = ownerWindow;
        nextButton.OnButtonClicked += OnNextClicked;
        parent.AddChild(nextButton.GameObject);
        nextButton.GameObject.Position = Vector2.Zero;

        int textX = (previousX + nextX + buttonWidth) / 2;
        pageText = UIManager.CreateText(parent, "Page 1/1", textColor, textX, y + 5, 1f);
        pageText.Alignment = TextAlignment.Center;
        parent.AddBehavior(pageText);

        HideControls();
    }

    internal void SetOwnerWindow(UIWindow? ownerWindow)
    {
        if (ownerWindow is null)
            return;

        previousButton.ownerWindow = ownerWindow;
        nextButton.ownerWindow = ownerWindow;
    }

    internal void SetPages(List<List<GameObject>> newPages, int page = 0)
    {
        pages = newPages;
        ApplyPage(page, notify: false);
    }

    internal void ApplyPage(int page, bool notify = false)
    {
        if (pages.Count == 0)
        {
            currentPage = 0;
            HideControls();
            return;
        }

        currentPage = Math.Clamp(page, 0, pages.Count - 1);

        for (int i = 0; i < pages.Count; i++)
        {
            if (i == currentPage)
                continue;

            foreach (GameObject item in pages[i])
                item.Disable();
        }

        foreach (GameObject item in pages[currentPage])
            item.Enable();

        if (pages.Count > 1)
        {
            previousButton.GameObject.Enable();
            nextButton.GameObject.Enable();
            pageText.Enable();
            pageText.Message = $"Page {currentPage + 1}/{pages.Count}";
            previousButton.DisableButton(currentPage <= 0);
            nextButton.DisableButton(currentPage >= pages.Count - 1);
        }
        else
        {
            HideControls();
        }

        if (notify)
            onPageChanged?.Invoke(currentPage);
    }

    internal void HideControls()
    {
        previousButton.GameObject.Disable();
        nextButton.GameObject.Disable();
        pageText.Disable();
    }

    internal int FindPageOf(GameObject? target)
    {
        if (target is null)
            return 0;

        for (int i = 0; i < pages.Count; i++)
        {
            if (pages[i].Contains(target))
                return i;
        }

        return 0;
    }

    internal static List<List<GameObject>> Split(IReadOnlyList<GameObject> items, int perPage)
    {
        var result = new List<List<GameObject>>();
        if (items.Count == 0 || perPage <= 0)
            return result;

        for (int i = 0; i < items.Count; i += perPage)
        {
            int count = Math.Min(perPage, items.Count - i);
            var page = new List<GameObject>(count);
            for (int j = 0; j < count; j++)
                page.Add(items[i + j]);
            result.Add(page);
        }

        return result;
    }

    private void OnPreviousClicked(object sender, ButtonClickedEventArgs e)
    {
        if (currentPage > 0)
            ApplyPage(currentPage - 1, notify: true);
    }

    private void OnNextClicked(object sender, ButtonClickedEventArgs e)
    {
        if (currentPage < pages.Count - 1)
            ApplyPage(currentPage + 1, notify: true);
    }
}

internal sealed class LateEnableHook : GameBehavior
{
    private readonly Action onLateEnabled;

    internal LateEnableHook(Action onLateEnabled)
    {
        this.onLateEnabled = onLateEnabled;
    }

    public override void OnLateEnabled()
    {
        onLateEnabled();
        base.OnLateEnabled();
    }
}

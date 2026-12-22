using Game.Core;
using Game.UI;
using System;
#if UNITY_EDITOR
using Game.Foundation;
using UnityEditor;
#endif

namespace Game.Editor
{
    public static class StackChecks
    {
        private sealed class View : IUIView
        {
            public bool Open;
            public bool Covered;
            public int Order;
            public void OnOpen() => Open = true;
            public void OnClose() => Open = false;
            public void OnCovered() => Covered = true;
            public void OnRevealed() => Covered = false;
            public void SetOrder(int order) => Order = order;
        }

#if UNITY_EDITOR
        [MenuItem("Tools/Project/Validate UI and Input Stacks")]
        private static void Validate()
        {
            Run();
            Log.Info("UI and input stack checks passed.");
        }
#endif

        public static void Run()
        {
            var ui = new UIStack();
            var input = new InputContextStack();
            var gameplay = input.Push(UIInputContexts.Gameplay());
            Require(input.Cursor == CursorPolicy.Locked && input.IsAllowed(InputCapability.Look), "Gameplay look");
            var pointer = input.Push(UIInputContexts.FreeCursor());
            Require(input.Cursor == CursorPolicy.Visible && input.IsAllowed(InputCapability.Move) &&
                !input.IsAllowed(InputCapability.Look) && !input.IsAllowed(InputCapability.Attack), "Free pointer");
            var window = input.Push(UIInputContexts.Inventory(null));
            Require(!input.IsAllowed(InputCapability.ToggleCursor), "Window must keep pointer");
            input.Remove(window);
            Require(input.Cursor == CursorPolicy.Visible && input.IsAllowed(InputCapability.ToggleCursor), "Restore pointer");
            input.Remove(pointer);
            var modal = input.Push(UIInputContexts.Modal());
            Require(input.Cursor == CursorPolicy.Visible && !input.IsAllowed(InputCapability.ToggleCursor), "Modal pointer");
            input.Remove(modal);
            Require(input.Cursor == CursorPolicy.Locked && input.IsAllowed(InputCapability.Look), "Restore look");
            input.Remove(gameplay);
            Require(input.Cursor == CursorPolicy.Inherit, "Session cleanup");
            var toast = new View();
            var inventory = new View();
            var shop = new View();
            var popup = new View();
            var toastHandle = ui.Push(toast, UILayer.Toast);
            var shopHandle = ui.Push(shop, UILayer.Window);
            var inventoryHandle = ui.Push(inventory, UILayer.Window);
            Require(input.IsAllowed(InputCapability.All), "Opening views changed input");
            Require(toast.Order > inventory.Order && inventory.Order > shop.Order, "Layer order");
            Require(ui.Push(shop, UILayer.Window) == shopHandle, "Duplicate window");

            var shopInput = input.Push(UIInputContexts.Modal());
            var inventoryInput = input.Push(UIInputContexts.Inventory(() => true));
            Require(!input.IsAllowed(InputCapability.Move), "Inventory over shop allowed movement");
            ui.BringToFront(shopHandle);
            Require(ui.Peek(UILayer.Window) == shop && input.TryCancel(), "Focus followed visual order");
            input.Remove(shopInput);
            Require(input.IsAllowed(InputCapability.Move) && !input.IsAllowed(InputCapability.Attack),
                "Removing shop failed to restore inherited movement");

            ui.Push(popup, UILayer.Popup, true);
            Require(shop.Covered && inventory.Covered && !toast.Covered, "Popup coverage");
            Require(input.IsAllowed(InputCapability.Move), "Visual coverage changed movement");
            Require(ui.Close(inventoryHandle) && !ui.Close(inventoryHandle), "Stale UI handle");
            Require(!input.IsAllowed(InputCapability.Attack), "Independent input handle lost");
            Require(ui.Pop(UILayer.Popup) && !popup.Open && !shop.Covered, "Uncover");
            Require(ui.Close(toastHandle) && ui.Close(shopHandle), "Window cleanup");
            input.Remove(inventoryInput);
            Require(input.IsAllowed(InputCapability.All), "Input cleanup");

            int count = 0;
            input.Push(UIInputContexts.Inventory(() => { count++; return true; }));
            InputContextHandle confirm = default;
            confirm = input.Push(UIInputContexts.Modal(() => { input.Remove(confirm); return false; }));
            Require(input.TryCancel() && count == 0, "Cancel dismissed two contexts");
            Require(input.TryCancel() && count == 1, "Second cancel did not reach inventory");
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }
    }
}

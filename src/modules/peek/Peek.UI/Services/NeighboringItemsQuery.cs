// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using CommunityToolkit.Mvvm.ComponentModel;
using Peek.UI.Helpers;
using Peek.UI.Models;

namespace Peek.UI
{
    public partial class NeighboringItemsQuery : ObservableObject
    {
        [ObservableProperty]
        private bool isMultipleFilesActivation;

#pragma warning disable CsWinRT1033 // Same [ComImport] shell interfaces as FileExplorerHelper.
        public NeighboringItems? GetNeighboringItems(Windows.Win32.Foundation.HWND foregroundWindowHandle)
        {
            var shellBrowser = FileExplorerHelper.GetShellBrowser(foregroundWindowHandle);
            var selectedItemsShellArray = shellBrowser == null ? null : FileExplorerHelper.GetShellItemArray(shellBrowser, onlySelectedFiles: true);
            var selectedItemsCount = selectedItemsShellArray?.GetCount() ?? 0;

            if (selectedItemsShellArray == null || selectedItemsCount < 1)
            {
                return null;
            }

            bool hasMoreThanOneItem = selectedItemsCount > 1;
            IsMultipleFilesActivation = hasMoreThanOneItem;

            var neighboringItemsShellArray = hasMoreThanOneItem ? selectedItemsShellArray : FileExplorerHelper.GetShellItemArray(shellBrowser!, onlySelectedFiles: false);
            return neighboringItemsShellArray == null ? null : new NeighboringItems(neighboringItemsShellArray);
        }
#pragma warning restore CsWinRT1033
    }
}

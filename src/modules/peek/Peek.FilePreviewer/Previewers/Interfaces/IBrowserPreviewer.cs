// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;

namespace Peek.FilePreviewer.Previewers.Interfaces
{
    public interface IBrowserPreviewer : IPreviewer, IPreviewTarget
    {
        public Uri? Preview { get; }

        public bool IsDevFilePreview { get; }

        public bool CustomContextMenu { get; }

        /// <summary>Gets a script that shows the same content in an already loaded Monaco page, or null.</summary>
        public string? MonacoScript { get; }
    }
}

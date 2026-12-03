// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

using ManagedCommon;

namespace Peek.FilePreviewer.Previewers
{
    public class MonacoHelper
    {
        public static readonly HashSet<string> SupportedMonacoFileTypes = GetExtensions();

        /// <summary>
        /// Virtual host mapped to Peek's temp folder while a Monaco page is shown; the page reads reused content from it.
        /// </summary>
        public const string ContentHostName = "powertoyspeekcontent";

        public static HashSet<string> GetExtensions()
        {
            HashSet<string> set = [];

            try
            {
                using JsonDocument languageListDocument = Microsoft.PowerToys.FilePreviewCommon.MonacoHelper.GetLanguages();
                JsonElement languageList = languageListDocument.RootElement.GetProperty("list");
                foreach (JsonElement e in languageList.EnumerateArray())
                {
                    if (e.TryGetProperty("extensions", out var extensions))
                    {
                        for (int j = 0; j < extensions.GetArrayLength(); j++)
                        {
                            set.Add(extensions[j].ToString());
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.LogError("Failed to get monaco extensions: " + ex.Message);
            }

            return set;
        }

        /// <summary>
        /// Prepares temp html for the previewing
        /// </summary>
        public static string PreviewTempFile(string fileText, string extension, string tempFolder, bool tryFormat, bool wrapText, bool stickyScroll, int fontSize, bool minimap, out string setContentScript)
        {
            return PreviewTempFile(fileText, extension, tempFolder, tryFormat, wrapText, stickyScroll, fontSize, minimap, ThemeHelpers.GetEffectiveAppTheme, out setContentScript);
        }

        internal static string PreviewTempFile(string fileText, string extension, string tempFolder, bool tryFormat, bool wrapText, bool stickyScroll, int fontSize, bool minimap, Func<AppTheme> getAppTheme)
        {
            return PreviewTempFile(fileText, extension, tempFolder, tryFormat, wrapText, stickyScroll, fontSize, minimap, getAppTheme, out _);
        }

        internal static string PreviewTempFile(string fileText, string extension, string tempFolder, bool tryFormat, bool wrapText, bool stickyScroll, int fontSize, bool minimap, Func<AppTheme> getAppTheme, out string setContentScript)
        {
            ArgumentNullException.ThrowIfNull(getAppTheme);

            // TODO: check if file is too big, add MaxFileSize to settings
            return InitializeIndexFileAndSelectedFile(fileText, extension, tempFolder, tryFormat, wrapText, stickyScroll, fontSize, minimap, getAppTheme, out setContentScript);
        }

        private static string InitializeIndexFileAndSelectedFile(string fileContent, string extension, string tempFolder, bool tryFormat, bool wrapText, bool stickyScroll, int fontSize, bool minimap, Func<AppTheme> getAppTheme, out string setContentScript)
        {
            string vsCodeLangSet = Microsoft.PowerToys.FilePreviewCommon.MonacoHelper.GetLanguage(extension);

            if (tryFormat)
            {
                var formatter = Microsoft.PowerToys.FilePreviewCommon.MonacoHelper.Formatters.SingleOrDefault(f => f.LangSet == vsCodeLangSet);
                if (formatter != null)
                {
                    try
                    {
                        fileContent = formatter.Format(fileContent);
                    }
                    catch (Exception ex)
                    {
                        Logger.LogError($"Failed to apply formatting", ex);
                    }
                }
            }

            string base64FileCode = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(fileContent));
            string theme = getAppTheme() == AppTheme.Dark ? "dark" : "light";

            // Same content and settings as the page below, for pushing into an already loaded Monaco page.
            // The text goes into its own file that the page reads through the ContentHostName mapping;
            // passing it inline would keep a multi-MB script string per file alive in the host.
            string contentName = Guid.NewGuid().ToString() + ".txt";
            File.WriteAllText(Path.Combine(tempFolder, contentName), fileContent, new UTF8Encoding(false));
            setContentScript = string.Format(
                CultureInfo.InvariantCulture,
                "ptSetContent({0}, {1}, {2}, {3}, {4}, {5}, {6})",
                JsonSerializer.Serialize("https://" + ContentHostName + "/" + contentName),
                JsonSerializer.Serialize(vsCodeLangSet),
                JsonSerializer.Serialize(theme),
                wrapText ? "true" : "false",
                minimap ? "true" : "false",
                stickyScroll ? "true" : "false",
                fontSize.ToString(CultureInfo.InvariantCulture));

            // prepping index html to load in
            string html = Microsoft.PowerToys.FilePreviewCommon.MonacoHelper.ReadIndexHtml();

            html = html.Replace("[[PT_LANG]]", vsCodeLangSet, StringComparison.InvariantCulture);
            html = html.Replace("[[PT_WRAP]]", wrapText ? "true" : "false", StringComparison.InvariantCulture);
            html = html.Replace("[[PT_CONTEXTMENU]]", "false", StringComparison.InvariantCulture);
            html = html.Replace("[[PT_STICKY_SCROLL]]", stickyScroll ? "true" : "false", StringComparison.InvariantCulture);
            html = html.Replace("[[PT_THEME]]", theme, StringComparison.InvariantCulture);
            html = html.Replace("[[PT_FONT_SIZE]]", fontSize.ToString(CultureInfo.InvariantCulture), StringComparison.InvariantCulture);
            html = html.Replace("[[PT_CODE]]", base64FileCode, StringComparison.InvariantCulture);
            html = html.Replace("[[PT_URL]]", Microsoft.PowerToys.FilePreviewCommon.MonacoHelper.VirtualHostName, StringComparison.InvariantCulture);
            html = html.Replace("[[PT_MINIMAP]]", minimap ? "true" : "false", StringComparison.InvariantCulture);

            string filename = tempFolder + "\\" + Guid.NewGuid().ToString() + ".html";
            File.WriteAllText(filename, html);
            return filename;
        }
    }
}

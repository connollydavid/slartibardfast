// /***************************************************************************
// Aaru Data Preservation Suite
// ----------------------------------------------------------------------------
//
// Filename       : WritableImagePaths.cs
// Author(s)      : Natalia Portillo <claunia@claunia.com>
//
// Component      : Media image formats.
//
// --[ Description ] ----------------------------------------------------------
//
//     Path helpers for writable media image plugins.
//
// --[ License ] --------------------------------------------------------------
//
//     This library is free software; you can redistribute it and/or modify
//     it under the terms of the GNU Lesser General Public License as
//     published by the Free Software Foundation; either version 2.1 of the
//     License, or (at your option) any later version.
//
//     This library is distributed in the hope that it will be useful, but
//     WITHOUT ANY WARRANTY; without even the implied warranty of
//     MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU
//     Lesser General Public License for more details.
//
//     You should have received a copy of the GNU Lesser General Public
//     License along with this library; if not, see <http://www.gnu.org/licenses/>.
//
// ----------------------------------------------------------------------------
// Copyright © 2011-2025 Natalia Portillo
// ****************************************************************************/

using System;
using System.IO;
using System.Runtime.InteropServices;

namespace Aaru.DiscImages
{
    /// <summary>Path helpers shared by the writable media image plugins</summary>
    static class WritableImagePaths
    {
        /// <summary>Checks whether two paths would open the same file, comparing full paths
        /// case-insensitively on platforms whose filesystems are case-insensitive</summary>
        /// <param name="pathA">First path</param>
        /// <param name="pathB">Second path</param>
        /// <returns><c>true</c> if both paths address the same file</returns>
        internal static bool SameFile(string pathA, string pathB)
        {
            string fullPathA = Path.GetFullPath(pathA);
            string fullPathB = Path.GetFullPath(pathB);

            StringComparison comparison = RuntimeInformation.IsOSPlatform(OSPlatform.Linux) ?
                                              StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;

            return string.Equals(fullPathA, fullPathB, comparison);
        }

        /// <summary>Builds the error message shown when the output path would collide with a data file
        /// the image format writes in addition to the descriptor</summary>
        /// <param name="outputPath">Path given by the user</param>
        /// <param name="dataPath">Path of the colliding data file</param>
        /// <returns>Human-readable error message</returns>
        internal static string CollisionErrorMessage(string outputPath, string dataPath)
        {
            return string.Format("Specified output path '{0}' would collide with data file '{1}' written by this " +
                                 "format. Use the descriptor file extension (e.g. '.cue') as output path.",
                                 outputPath, dataPath);
        }
    }
}

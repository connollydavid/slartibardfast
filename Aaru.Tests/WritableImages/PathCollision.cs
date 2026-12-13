// /***************************************************************************
// Aaru Data Preservation Suite
// ----------------------------------------------------------------------------
//
// Filename       : PathCollision.cs
// Author(s)      : Natalia Portillo <claunia@claunia.com>
//
// Component      : Writable media image formats tests.
//
// --[ Description ] ----------------------------------------------------------
//
//     Tests that writable image plugins refuse output paths that would
//     collide with the data files they write next to the descriptor, instead
//     of failing later with a confusing sharing violation.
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

using System.Collections.Generic;
using System.IO;
using Aaru.CommonTypes;
using Aaru.CommonTypes.Enums;
using Aaru.CommonTypes.Interfaces;
using Aaru.DiscImages;
using NUnit.Framework;
using FluentAssertions;

namespace Aaru.Tests.WritableImages
{
    [TestFixture]
    public class PathCollision
    {
        // Plugins whose data file name is derived from the output path base name: when the output
        // path carries a data file extension the plugin must refuse it in Create(), before any file
        // is created
        static readonly (IWritableImage plugin, MediaType mediaType, uint sectorSize, string collidingPath,
                         string descriptorPath)[] _collisions =
        {
            (new CdrWin(), MediaType.CDROM, 2048, "collision_test.bin", "collision_test.cue"),
            (new Cdrdao(), MediaType.CDROM, 2048, "collision_test.bin", "collision_test.toc"),
            (new CloneCd(), MediaType.CDROM, 2048, "collision_test.img", "collision_test.ccd"),
            // The subchannel file is opened later, but the descriptor is already open by then
            (new CloneCd(), MediaType.CDROM, 2048, "collision_test.sub", "collision_test.ccd"),
            (new Alcohol120(), MediaType.CDROM, 2048, "collision_test.mdf", "collision_test.mds")
        };

        [Test]
        public void TestDataExtensionIsRefused()
        {
            string tempDirectory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(tempDirectory);

            try
            {
                for(int index = 0; index < _collisions.Length; index++)
                {
                    var entry = _collisions[index];
                    string entryDirectory = Path.Combine(tempDirectory, index.ToString());
                    Directory.CreateDirectory(entryDirectory);
                    string outputPath = Path.Combine(entryDirectory, entry.collidingPath);

                    bool ret = entry.plugin.Create(outputPath, entry.mediaType, new Dictionary<string, string>(), 300,
                                                   entry.sectorSize);

                    ret.Should().
                        BeFalse("plugin {0} must refuse an output path that collides with its data file (error: {1})",
                                entry.plugin.GetType().Name, entry.plugin.ErrorMessage);

                    entry.plugin.ErrorMessage.Should().
                        Contain("would collide with data file", "plugin {0} must explain the collision",
                                entry.plugin.GetType().Name);

                    // The refusal must happen before any file is created
                    new DirectoryInfo(entryDirectory).GetFiles().Should().
                        BeEmpty("plugin {0} must not create files when refusing the path",
                                entry.plugin.GetType().Name);
                }
            }
            finally
            {
                Directory.Delete(tempDirectory, true);
            }
        }

        [Test]
        public void TestDescriptorExtensionIsAccepted()
        {
            string tempDirectory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(tempDirectory);

            try
            {
                for(int index = 0; index < _collisions.Length; index++)
                {
                    var entry = _collisions[index];
                    string entryDirectory = Path.Combine(tempDirectory, index.ToString());
                    Directory.CreateDirectory(entryDirectory);
                    string outputPath = Path.Combine(entryDirectory, entry.descriptorPath);

                    bool ret = entry.plugin.Create(outputPath, entry.mediaType, new Dictionary<string, string>(), 300,
                                                   entry.sectorSize);

                    ret.Should().
                        BeTrue("plugin {0} must accept its descriptor extension (error: {1})",
                               entry.plugin.GetType().Name, entry.plugin.ErrorMessage);

                    // Some plugins cannot Close cleanly without a track list, leaving handles open:
                    // ignore Close failures and clean up on a best-effort basis
                    try
                    {
                        entry.plugin.Close();
                    }
                    catch
                    {
                        // Best effort
                    }
                }
            }
            finally
            {
                try
                {
                    Directory.Delete(tempDirectory, true);
                }
                catch(IOException)
                {
                    // Handles still open by a plugin that cannot Close without tracks
                }
            }
        }
    }
}

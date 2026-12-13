// /***************************************************************************
// Aaru Data Preservation Suite
// ----------------------------------------------------------------------------
//
// Filename       : SectorTags.cs
// Author(s)      : Natalia Portillo <claunia@claunia.com>
//
// Component      : Device structures decoders tests.
//
// --[ Description ] ----------------------------------------------------------
//
//     Tests decoding of the per-sector tags found on CD disc images, using
//     bytes as they are found on a pressed data CD-ROM (mode 1) as fixtures.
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
using Aaru.Checksums;
using FluentAssertions;
using NUnit.Framework;

namespace Aaru.Tests.Devices.CD
{
    [TestFixture]
    public class SectorTags
    {
        static readonly byte[] _validSync =
        {
            0x00, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0x00
        };

        [Test]
        public void Test()
        {
            Decoders.CD.SectorTags.Sync(_validSync).Should().Contain("Valid CD sector sync pattern");

            var brokenSync = (byte[])_validSync.Clone();
            brokenSync[5] = 0x00;

            Decoders.CD.SectorTags.Sync(brokenSync).Should().Contain("Non-standard sector sync");

            // Sector header of LBA 0 of a pressed mode 1 data track
            var header =
                new byte[]
                {
                    0x00, 0x02, 0x00, 0x01
                };

            string headerLine = Decoders.CD.SectorTags.Header(header);

            headerLine.Should().Contain("MSF 00:02:00");
            headerLine.Should().Contain("LBA 0");
            headerLine.Should().Contain("mode 1");

            // Subchannel tag of the same sector: all-zero P, mode 1 Q, empty R-W, stored
            // bit-interleaved as returned by the drive
            var sequential = new byte[96];
            var q = new byte[12]
            {
                0x41,
                0x01,
                0x01,
                0x00, 0x00, 0x00,
                0x00,
                0x00, 0x02, 0x00,
                0x00, 0x00
            };

            CRC16CCITTContext.Data(q, 10, out byte[] crc);

            q[10] = crc[0];
            q[11] = crc[1];

            Array.Copy(q, 0, sequential, 12, 12);

            var block = new byte[96];

            for(int frame = 0; frame < 96; frame++)
                for(int channel = 0; channel < 8; channel++)
                {
                    int bit = (sequential[channel * 12 + frame / 8] >> (7 - frame % 8)) & 1;
                    block[frame] |= (byte)(bit << (7 - channel));
                }

            string subchannelLine = Decoders.CD.SectorTags.Subchannel(block, 0);

            subchannelLine.Should().Contain("Q mode 1 position: track 1 index 1");
            subchannelLine.Should().Contain("copy prohibited");
            subchannelLine.Should().Contain("Q CRC 0x");
            subchannelLine.Should().Contain("(OK)");
            subchannelLine.Should().Contain("R-W empty");
            subchannelLine.Should().NotContain("POSITION MISMATCH");

            Decoders.CD.SectorTags.Edc(new byte[]
            {
                0x78, 0x56, 0x34, 0x12
            }).Should().Contain("0x12345678");

            Decoders.CD.SectorTags.TrackFlags(new byte[]
            {
                0x04
            }).Should().Contain("data track").And.Contain("copy prohibited");

            Decoders.CD.SectorTags.TrackFlags(new byte[]
            {
                0x03
            }).Should().Contain("audio track").And.Contain("copy permitted");
        }
    }
}

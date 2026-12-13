// /***************************************************************************
// Aaru Data Preservation Suite
// ----------------------------------------------------------------------------
//
// Filename       : TOC.cs
// Author(s)      : Natalia Portillo <claunia@claunia.com>
//
// Component      : Device structures decoders tests.
//
// --[ Description ] ----------------------------------------------------------
//
//     Tests decoding and prettifying of MMC formatted TOC responses, using the
//     response of the Sound Blaster Audigy 4 Pro retail disc (one data track
//     starting at LBA 0, lead-out at LBA 192480) as fixture.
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

using System.Linq;
using Aaru.Decoders.CD;
using FluentAssertions;
using NUnit.Framework;

namespace Aaru.Tests.Devices.CD
{
    [TestFixture]
    public class Toc
    {
        readonly byte[] _tocResponse =
        {
            // READ TOC/PMA/ATIP, formatted TOC (format 0), MSF bit cleared, address form is LBA
            0x00, 0x12, // DataLength = 18
            0x01,       // FirstTrack = 1
            0x01,       // LastTrack = 1
            // Track descriptor: track 1
            0x00,       // Reserved
            0x14,       // ADR = 1 (current position), CONTROL = 4 (data track)
            0x01,       // TrackNumber = 1
            0x00,       // Reserved
            0x00, 0x00, 0x00, 0x00, // TrackStartAddress = 0 (LBA)
            // Track descriptor: lead-out
            0x00,       // Reserved
            0x14,       // ADR = 1 (current position), CONTROL = 4 (data track)
            0xAA,       // TrackNumber = 0xAA (lead-out)
            0x00,       // Reserved
            0x00, 0x02, 0xEF, 0xE0  // TrackStartAddress = 192480 (LBA)
        };

        [Test]
        public void Test()
        {
            Decoders.CD.TOC.CDTOC? decoded = Decoders.CD.TOC.Decode(_tocResponse);

            decoded.Should().NotBeNull();

            decoded.Value.FirstTrack.Should().Be(0x01);
            decoded.Value.LastTrack.Should().Be(0x01);
            decoded.Value.TrackDescriptors.Length.Should().Be(2);
            decoded.Value.TrackDescriptors[0].TrackNumber.Should().Be(0x01);
            decoded.Value.TrackDescriptors[0].ADR.Should().Be(1);
            decoded.Value.TrackDescriptors[0].CONTROL.Should().Be(4);
            decoded.Value.TrackDescriptors[0].TrackStartAddress.Should().Be(0);
            decoded.Value.TrackDescriptors[1].TrackNumber.Should().Be(0xAA);
            decoded.Value.TrackDescriptors[1].TrackStartAddress.Should().Be(192480);

            string prettifiedLba = Decoders.CD.TOC.Prettify(decoded, TrackAddressForm.Lba);

            prettifiedLba.Should().Contain("Track starts at LBA 0, or MSF 00:02:00");
            prettifiedLba.Should().Contain("Track starts at LBA 192480, or MSF 42:48:30");

            string prettifiedUnknown = Decoders.CD.TOC.Prettify(decoded, TrackAddressForm.Unknown);

            prettifiedUnknown.Should().Contain("Track start address is 0;");
            prettifiedUnknown.Should().Contain("Track start address is 192480;");
            prettifiedUnknown.Should().Contain("if LBA, it is MSF 00:02:00");
            prettifiedUnknown.Should().Contain("if LBA, it is MSF 42:48:30");
        }
    }
}

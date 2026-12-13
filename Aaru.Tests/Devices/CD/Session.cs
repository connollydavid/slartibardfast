// /***************************************************************************
// Aaru Data Preservation Suite
// ----------------------------------------------------------------------------
//
// Filename       : Session.cs
// Author(s)      : Natalia Portillo <claunia@claunia.com>
//
// Component      : Device structures decoders tests.
//
// --[ Description ] ----------------------------------------------------------
//
//     Tests decoding and prettifying of MMC session information responses,
//     using the response of the Sound Blaster Audigy 4 Pro retail disc (one
//     complete session whose only track starts at MSF 00:02:00) as fixture.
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

using Aaru.Decoders.CD;
using FluentAssertions;
using NUnit.Framework;

namespace Aaru.Tests.Devices.CD
{
    [TestFixture]
    public class Session
    {
        readonly byte[] _sessionResponse =
        {
            // READ TOC/PMA/ATIP, session information (format 1), MSF bit set, address form is MSF
            0x00, 0x0A, // DataLength = 10
            0x01,       // FirstCompleteSession = 1
            0x01,       // LastCompleteSession = 1
            // Track descriptor
            0x00,       // Reserved
            0x14,       // ADR = 1 (current position), CONTROL = 4 (data track)
            0x01,       // TrackNumber = 1
            0x00,       // Reserved
            0x00, 0x00, 0x02, 0x00  // TrackStartAddress = 0x00000200, packed MSF 00:02:00
        };

        [Test]
        public void Test()
        {
            Decoders.CD.Session.CDSessionInfo? decoded = Decoders.CD.Session.Decode(_sessionResponse);

            decoded.Should().NotBeNull();

            decoded.Value.FirstCompleteSession.Should().Be(0x01);
            decoded.Value.LastCompleteSession.Should().Be(0x01);
            decoded.Value.TrackDescriptors.Length.Should().Be(1);
            decoded.Value.TrackDescriptors[0].TrackNumber.Should().Be(0x01);
            decoded.Value.TrackDescriptors[0].ADR.Should().Be(1);
            decoded.Value.TrackDescriptors[0].CONTROL.Should().Be(4);
            decoded.Value.TrackDescriptors[0].TrackStartAddress.Should().Be(0x00000200);

            string prettifiedMsf = Decoders.CD.Session.Prettify(decoded, TrackAddressForm.Msf);

            prettifiedMsf.Should().Contain("Track starts at MSF 00:02:00, or LBA 0");

            string prettifiedUnknown = Decoders.CD.Session.Prettify(decoded, TrackAddressForm.Unknown);

            prettifiedUnknown.Should().Contain("Track start address is 512;");
            prettifiedUnknown.Should().Contain("if MSF, it is LBA 0");
        }
    }
}

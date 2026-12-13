// /***************************************************************************
// Aaru Data Preservation Suite
// ----------------------------------------------------------------------------
//
// Filename       : TrackAddress.cs
// Author(s)      : Natalia Portillo <claunia@claunia.com>
//
// Component      : Device structures decoders tests.
//
// --[ Description ] ----------------------------------------------------------
//
//     Tests conversion between MMC packed MSF track addresses and LBA.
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
using NUnit.Framework;
using FluentAssertions;

namespace Aaru.Tests.Devices.CD
{
    [TestFixture]
    public class TrackAddress
    {
        readonly (uint packed, byte minute, byte second, byte frame)[] _packedMsfWords =
        {
            // Track 1 start of the Sound Blaster Audigy 4 Pro retail disc, READ SESSION INFORMATION
            (0x00000200, 0x00, 0x02, 0x00),
            // Lead-out of the same disc, 42:48:30
            (0x002A301E, 0x2A, 0x30, 0x1E)
        };

        readonly long[] _lbas =
        {
            0, 192480
        };

        [Test]
        public void Test()
        {
            foreach((uint packed, byte minute, byte second, byte frame) entry in _packedMsfWords)
            {
                (byte decodedMinute, byte decodedSecond, byte decodedFrame) = Decoders.CD.TrackAddress.DecodeMsfWord(entry.packed);

                decodedMinute.Should().Be(entry.minute);
                decodedSecond.Should().Be(entry.second);
                decodedFrame.Should().Be(entry.frame);
            }

            foreach(long lba in _lbas)
            {
                (byte minute, byte second, byte frame) msf = Decoders.CD.TrackAddress.LbaToMsf(lba);

                Decoders.CD.TrackAddress.MsfToLba(msf.minute, msf.second, msf.frame).Should().Be(lba);
            }

            // LBA 0 is MSF 00:02:00, LBA 192480 is MSF 42:48:30
            (byte m0, byte s0, byte f0) = Decoders.CD.TrackAddress.LbaToMsf(0);

            m0.Should().Be(0x00);
            s0.Should().Be(0x02);
            f0.Should().Be(0x00);

            (byte m1, byte s1, byte f1) = Decoders.CD.TrackAddress.LbaToMsf(192480);

            m1.Should().Be(0x2A);
            s1.Should().Be(0x30);
            f1.Should().Be(0x1E);
        }
    }
}

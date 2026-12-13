// /***************************************************************************
// Aaru Data Preservation Suite
// ----------------------------------------------------------------------------
//
// Filename       : Subchannel.cs
// Author(s)      : Natalia Portillo <claunia@claunia.com>
//
// Component      : Device structures decoders tests.
//
// --[ Description ] ----------------------------------------------------------
//
//     Tests that Q subchannel prettifying marks position mismatches between
//     the Q absolute position and the sector the subchannel was read from.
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
    public class Subchannel
    {
        static byte[] BuildQFrame(int absoluteLba)
        {
            long           msf       = absoluteLba + 150;
            (long m, long s, long f) = (msf / 4500, msf % 4500 / 75, msf % 4500 % 75);

            var q = new byte[12]
            {
                // CONTROL = 4 (data), ADR = 1 (current position)
                0x41,
                0x01,             // track 1
                0x01,             // index 1
                0x00, 0x00, 0x00, // relative position 00:00:00
                0x00,             // zero
                (byte)m, (byte)s, (byte)f,
                0x00, 0x00
            };

            CRC16CCITTContext.Data(q, 10, out byte[] crc);

            q[10] = crc[0];
            q[11] = crc[1];

            return q;
        }

        [Test]
        public void Test()
        {
            // Q absolute position matches the sector the subchannel belongs to
            string aligned = Decoders.CD.Subchannel.PrettifyQ(BuildQFrame(0), false, 0, false, false, true);

            aligned.Should().NotContain("POSITION MISMATCH");
            aligned.Should().Contain("Q CRC");

            // A drive returning the subchannel stream misaligned by one sector
            string misaligned = Decoders.CD.Subchannel.PrettifyQ(BuildQFrame(1), false, 0, false, false, true);

            misaligned.Should().Contain("POSITION MISMATCH: Q points to LBA 1");
            misaligned.Should().Contain("absolute position 00:02:01 (LBA 1)");

            // CRC-invalid frames are never marked, the position cannot be trusted
            var badCrcFrame = BuildQFrame(1);
            badCrcFrame[10] ^= 0xFF;

            string badCrc = Decoders.CD.Subchannel.PrettifyQ(badCrcFrame, false, 0, false, false, true);

            badCrc.Should().NotContain("POSITION MISMATCH");
            badCrc.Should().Contain("Q CRC 0x");
            badCrc.Should().Contain("BAD");
        }
    }
}

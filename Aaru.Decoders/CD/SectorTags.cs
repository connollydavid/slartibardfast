// /***************************************************************************
// Aaru Data Preservation Suite
// ----------------------------------------------------------------------------
//
// Filename       : SectorTags.cs
// Author(s)      : Natalia Portillo <claunia@claunia.com>
//
// Component      : Device structures decoders.
//
// --[ Description ] ----------------------------------------------------------
//
//     Decodes the per-sector tags found on CD disc images.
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
using System.Diagnostics.CodeAnalysis;
using Aaru.CommonTypes.Enums;

namespace Aaru.Decoders.CD
{
    /// <summary>Decodes the per-sector tags found on CD disc images</summary>
    [SuppressMessage("ReSharper", "InconsistentNaming"), SuppressMessage("ReSharper", "MemberCanBeInternal"),
     SuppressMessage("ReSharper", "MemberCanBePrivate.Global")]
    public static class SectorTags
    {
        static readonly byte[] _syncPattern =
        {
            0x00, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0x00
        };

        /// <summary>Decodes the 12-byte CD sector sync pattern tag</summary>
        /// <param name="tag">Tag contents</param>
        /// <returns>Human-readable description</returns>
        public static string Sync(byte[] tag)
        {
            if(tag == null || tag.Length != 12)
                return "Sector sync tag is missing or has an unexpected length";

            bool matches = true;

            for(int i = 0; i < 12; i++)
            {
                if(tag[i] == _syncPattern[i])
                    continue;

                matches = false;

                break;
            }

            return matches ? "Valid CD sector sync pattern" :
                             $"Non-standard sector sync: {BitConverter.ToString(tag).Replace('-', ' ')}";
        }

        /// <summary>Decodes the 4-byte CD sector header tag (MSF in BCD and mode, as found in the
        /// raw sector)</summary>
        /// <param name="tag">Tag contents</param>
        /// <returns>Human-readable description</returns>
        public static string Header(byte[] tag)
        {
            if(tag == null || tag.Length != 4)
                return "Sector header tag is missing or has an unexpected length";

            int minute = ((tag[0] >> 4) * 10) + (tag[0] & 0x0F);
            int second = ((tag[1] >> 4) * 10) + (tag[1] & 0x0F);
            int frame  = ((tag[2] >> 4) * 10) + (tag[2] & 0x0F);

            return $"Sector header: MSF {minute:D2}:{second:D2}:{frame:D2} (LBA {minute * 60 * 75 + second * 75 + frame - 150}), mode {tag[3]}";
        }

        /// <summary>Decodes the 4-byte CD mode 2 sub-header tag</summary>
        /// <param name="tag">Tag contents</param>
        /// <returns>Human-readable description</returns>
        public static string SubHeader(byte[] tag)
        {
            if(tag == null || tag.Length != 4)
                return "Sector sub-header tag is missing or has an unexpected length";

            bool form2      = (tag[2] & 0x20) != 0;
            bool data       = (tag[2] & 0x10) != 0;
            bool video      = (tag[2] & 0x04) != 0;
            bool audio      = (tag[2] & 0x08) != 0;
            bool realTime   = (tag[2] & 0x02) != 0;
            bool endOfRecord = (tag[2] & 0x01) != 0;

            return $"Sector sub-header: file number {tag[0]}, channel {tag[1] & 0x1F}, {(form2 ? "form 2" : "form 1")}, " +
                   $"{(data ? "data" : video ? "video" : audio ? "audio" : "empty")} sector" +
                   $"{(realTime ? ", real-time" : "")}{(endOfRecord ? ", end of record" : "")}";
        }

        /// <summary>Decodes the 4-byte CD sector EDC tag</summary>
        /// <param name="tag">Tag contents</param>
        /// <returns>Human-readable description</returns>
        public static string Edc(byte[] tag)
        {
            if(tag == null || tag.Length != 4)
                return "Sector EDC tag is missing or has an unexpected length";

            return $"Sector EDC: 0x{tag[3]:X2}{tag[2]:X2}{tag[1]:X2}{tag[0]:X2}";
        }

        /// <summary>Describes an ECC tag (P parities, Q parities or combined)</summary>
        /// <param name="tag">Tag contents</param>
        /// <returns>Human-readable description</returns>
        public static string Ecc(byte[] tag)
        {
            if(tag == null || tag.Length == 0)
                return "Sector ECC tag is missing or empty";

            int shown = Math.Min(tag.Length, 32);

            return $"Sector ECC, {tag.Length} bytes, starts with {BitConverter.ToString(tag, 0, shown).Replace('-', ' ')}";
        }

        /// <summary>Decodes the 96-byte subchannel tag of a sector (P, Q and R-W channels). Tags store
        /// the subchannel as returned by the drive, bit-interleaved across the 96 frames; P, Q and R-W
        /// are de-interleaved to their sequential form before decoding.</summary>
        /// <param name="tag">Tag contents</param>
        /// <param name="lba">Sector the tag belongs to, used for position mismatch marking</param>
        /// <returns>Human-readable description</returns>
        public static string Subchannel(byte[] tag, long lba)
        {
            if(tag == null || tag.Length != 96)
                return "Sector subchannel tag is missing or has an unexpected length";

            byte[] sequential = Decoders.CD.Subchannel.Deinterleave(tag);

            var q      = new byte[12];
            Array.Copy(sequential, 12, q, 0, 12);
            string qLine = Decoders.CD.Subchannel.PrettifyQ(q, false, lba, false, false, true);

            bool rwEmpty = true;

            for(int i = 24; i < 96; i++)
            {
                if(sequential[i] == 0)
                    continue;

                rwEmpty = false;

                break;
            }

            return $"Sector subchannel: {qLine}, R-W {(rwEmpty ? "empty" : "not empty")}";
        }

        /// <summary>Decodes a track flags tag (the CONTROL nibble of the track's Q subchannel)</summary>
        /// <param name="tag">Tag contents</param>
        /// <returns>Human-readable description</returns>
        public static string TrackFlags(byte[] tag)
        {
            if(tag == null || tag.Length == 0)
                return "Track flags tag is missing or empty";

            byte flags = tag[0];

            bool data  = (flags & 0x04) != 0;
            bool copy  = (flags & 0x02) != 0;
            bool four  = (flags & 0x08) != 0;
            bool preEm = (flags & 0x01) != 0;

            return $"Track flags: {(data ? "data" : "audio")} track{(four ? ", quadraphonic" : "")}" +
                   $"{(copy ? ", copy permitted" : ", copy prohibited")}{(preEm ? ", pre-emphasis" : "")}";
        }
    }
}

// /***************************************************************************
// Aaru Data Preservation Suite
// ----------------------------------------------------------------------------
//
// Filename       : TrackAddress.cs
// Author(s)      : Natalia Portillo <claunia@claunia.com>
//
// Component      : Device structures decoders.
//
// --[ Description ] ----------------------------------------------------------
//
//     Converts between MMC packed MSF track addresses and LBA.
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
// Copyright © 2011-2026 Natalia Portillo
// ****************************************************************************/

using System.Diagnostics.CodeAnalysis;

namespace Aaru.Decoders.CD;
    /// <summary>Form in which a track address found in an MMC response is encoded</summary>
    public enum TrackAddressForm
    {
        /// <summary>Logical block address</summary>
        Lba,
        /// <summary>Packed MSF: frame in byte 0, seconds in byte 1, minutes in byte 2, byte 3 reserved</summary>
        Msf,
        /// <summary>Form is not known, e.g. when read from a disc image of unknown provenance</summary>
        Unknown
    }

    /// <summary>Helpers to convert between MMC packed MSF track addresses and LBA</summary>
    [SuppressMessage("ReSharper", "InconsistentNaming"), SuppressMessage("ReSharper", "MemberCanBeInternal"),
     SuppressMessage("ReSharper", "MemberCanBePrivate.Global")]
    public static class TrackAddress
    {
        /// <summary>Decodes a packed MMC MSF word: frame in byte 0, seconds in byte 1, minutes in byte 2,
        /// byte 3 reserved. Minute, second and frame numbers are converted as plain binary values,
        /// consistently with the rest of the CD decoders.</summary>
        /// <param name="packedMsf">Packed MSF word as found in an MMC response</param>
        /// <returns>Minute, second and frame</returns>
        public static (byte minute, byte second, byte frame) DecodeMsfWord(uint packedMsf)
        {
            return ((byte)((packedMsf & 0x00FF0000) >> 16),
                    (byte)((packedMsf & 0x0000FF00) >> 8),
                    (byte)(packedMsf & 0x000000FF));
        }

        /// <summary>Converts a logical block address to its equivalent MM:SS:FF, relative to the start of
        /// the program area</summary>
        /// <param name="lba">Logical block address</param>
        /// <returns>Minute, second and frame</returns>
        public static (byte minute, byte second, byte frame) LbaToMsf(long lba)
        {
            return ((byte)((lba + 150) / 75 / 60), (byte)((lba + 150) / 75 % 60), (byte)((lba + 150) % 75));
        }

        /// <summary>Converts an MM:SS:FF position, relative to the start of the program area, to its
        /// equivalent logical block address</summary>
        /// <param name="minute">Minute</param>
        /// <param name="second">Second</param>
        /// <param name="frame">Frame</param>
        /// <returns>Logical block address</returns>
        public static long MsfToLba(byte minute, byte second, byte frame)
        {
            return minute * 60 * 75 + second * 75 + frame - 150;
        }

        /// <summary>Builds the line describing a track start address, honouring the known address form.
        /// MMC responses give the address either as a logical block address or as a packed MSF word
        /// depending on the command and its MSF bit; when the form is unknown both readings are shown
        /// because no byte pattern can discriminate them reliably.</summary>
        /// <param name="address">Track start address as found in the MMC response</param>
        /// <param name="form">Known form of the address</param>
        /// <returns>Human-readable line</returns>
        public static string DescribeTrackStart(uint address, TrackAddressForm form)
        {
            switch(form)
            {
                case TrackAddressForm.Lba:
                {
                    (byte minute, byte second, byte frame) msf = LbaToMsf(address);

                    return string.Format(Localization.Track_starts_at_LBA_0_or_MSF_2_3,
                                         address,
                                         msf.minute,
                                         msf.second,
                                         msf.frame);
                }
                case TrackAddressForm.Msf:
                {
                    (byte minute, byte second, byte frame) msf = DecodeMsfWord(address);

                    return string.Format(Localization.Track_starts_at_MSF_2_3_or_LBA_0,
                                         msf.minute,
                                         msf.second,
                                         msf.frame,
                                         MsfToLba(msf.minute, msf.second, msf.frame));
                }
                default:
                {
                    (byte minute, byte second, byte frame) asLba = LbaToMsf(address);
                    (byte minute, byte second, byte frame) asMsf = DecodeMsfWord(address);

                    return string
                          .Format(Localization.Track_start_address_is_0_if_LBA_it_is_MSF_2_3_if_MSF_it_is_LBA_4,
                                  address,
                                  asLba.minute,
                                  asLba.second,
                                  asLba.frame,
                                  MsfToLba(asMsf.minute, asMsf.second, asMsf.frame));
                }
            }
        }
    }


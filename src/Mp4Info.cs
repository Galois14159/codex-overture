using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace CodexOverture
{
    // The frames of an MP4's video track, in presentation order. Frames are numbered from 1.
    internal sealed class VideoFrames
    {
        private readonly double[] starts;

        internal VideoFrames(double[] starts, double end)
        {
            this.starts = starts;
            End = end;
        }

        internal int Count
        {
            get { return starts.Length; }
        }

        // When the last frame stops showing, in seconds.
        internal double End { get; private set; }

        // When frame n (1-based) starts showing.
        internal double StartOf(int frame)
        {
            return starts[frame - 1];
        }

        // The frame on screen at the given time: the last one that has started by then.
        internal int FrameAt(double seconds)
        {
            int index = Array.BinarySearch(starts, seconds + 1e-6);
            if (index < 0) index = ~index - 1;
            return Math.Max(1, Math.Min(starts.Length, index + 1));
        }

        // Where to seek to show frame n. A quarter frame in, so rounding can never land on the
        // frame before: Chromium shows the frame whose time span contains the seek target.
        internal double SeekTimeOf(int frame)
        {
            double next = frame < starts.Length ? starts[frame] : End;
            return starts[frame - 1] + (next - starts[frame - 1]) / 4;
        }
    }

    // Reads an MP4's running time and its video frame times from the box headers ("moov"),
    // without decoding anything. The moov box may sit at the start or at the end of the file.
    internal static class Mp4Info
    {
        // Seconds, or null when the file has no usable movie header.
        internal static double? ReadDurationSeconds(string path)
        {
            using (var stream = File.OpenRead(path))
            {
                Box moov;
                if (!FindBox(stream, 0, stream.Length, "moov", out moov)) return null;
                Box mvhd;
                if (!FindBox(stream, moov.Start, moov.End, "mvhd", out mvhd)) return null;

                stream.Position = mvhd.Start;
                int version = stream.ReadByte();
                Skip(stream, 3);
                ulong timescale;
                ulong duration;
                if (version == 1)
                {
                    Skip(stream, 16);
                    timescale = ReadUInt32(stream);
                    duration = ReadUInt64(stream);
                    if (duration == ulong.MaxValue) return null;
                }
                else
                {
                    Skip(stream, 8);
                    timescale = ReadUInt32(stream);
                    duration = ReadUInt32(stream);
                    if (duration == uint.MaxValue) return null;
                }
                if (timescale == 0 || duration == 0) return null;
                return (double)duration / timescale;
            }
        }

        // When the video track's last frame ends, in seconds, or 0 when it cannot be read. The
        // file's duration can be longer when its audio runs on.
        internal static double VideoEnd(string path)
        {
            VideoFrames frames = ReadFrames(path);
            return frames == null ? 0 : frames.End;
        }

        // Far above any clip under the 30-second limit, even at a few hundred frames a second.
        private const int MaxFrames = 100000;

        // The video track's frames, or null when the file has none that can be read.
        internal static VideoFrames ReadFrames(string path)
        {
            try
            {
                using (var stream = File.OpenRead(path))
                {
                    Box moov;
                    if (!FindBox(stream, 0, stream.Length, "moov", out moov)) return null;
                    foreach (Box trak in Children(stream, moov))
                    {
                        if (trak.Type != "trak") continue;
                        VideoFrames frames = ReadTrack(stream, trak);
                        if (frames != null) return frames;
                    }
                    return null;
                }
            }
            catch (EndOfStreamException) { return null; }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }

        private static VideoFrames ReadTrack(Stream stream, Box trak)
        {
            Box mdia, hdlr, mdhd, minf, stbl, stts;
            if (!FindBox(stream, trak.Start, trak.End, "mdia", out mdia)) return null;
            if (!FindBox(stream, mdia.Start, mdia.End, "hdlr", out hdlr)) return null;
            stream.Position = hdlr.Start + 8;
            if (ReadType(stream) != "vide") return null;
            if (!FindBox(stream, mdia.Start, mdia.End, "mdhd", out mdhd)) return null;
            if (!FindBox(stream, mdia.Start, mdia.End, "minf", out minf)) return null;
            if (!FindBox(stream, minf.Start, minf.End, "stbl", out stbl)) return null;
            if (!FindBox(stream, stbl.Start, stbl.End, "stts", out stts)) return null;

            stream.Position = mdhd.Start;
            int version = stream.ReadByte();
            Skip(stream, 3 + (version == 1 ? 16 : 8));
            double timescale = ReadUInt32(stream);
            if (timescale <= 0) return null;

            // Decode times from stts; composition offsets (ctts) turn them into display times.
            var times = new List<long>();
            long last = 0;
            stream.Position = stts.Start + 4;
            uint entries = ReadUInt32(stream);
            // A damaged table can claim billions of frames; no 30-second clip comes near.
            if (entries > (stts.End - stream.Position) / 8) return null;
            long dts = 0;
            for (uint i = 0; i < entries; i++)
            {
                uint count = ReadUInt32(stream);
                uint delta = ReadUInt32(stream);
                if (count > MaxFrames - times.Count) return null;
                for (uint j = 0; j < count; j++)
                {
                    times.Add(dts);
                    dts += delta;
                    last = delta;
                }
            }
            if (times.Count == 0) return null;

            Box ctts;
            if (FindBox(stream, stbl.Start, stbl.End, "ctts", out ctts))
            {
                stream.Position = ctts.Start;
                bool signed = stream.ReadByte() == 1;
                Skip(stream, 3);
                uint runs = ReadUInt32(stream);
                int sample = 0;
                for (uint i = 0; i < runs && sample < times.Count; i++)
                {
                    uint count = ReadUInt32(stream);
                    uint raw = ReadUInt32(stream);
                    long offset = signed ? (long)(int)raw : (long)raw;
                    for (uint j = 0; j < count && sample < times.Count; j++) times[sample++] += offset;
                }
            }

            // The edit list says where the track's timeline begins (encoders shift it by the
            // first frame's composition offset); without one, the earliest frame starts at 0.
            times.Sort();
            long shift = times[0];
            Box edts, elst;
            if (FindBox(stream, trak.Start, trak.End, "edts", out edts) && FindBox(stream, edts.Start, edts.End, "elst", out elst))
            {
                stream.Position = elst.Start;
                int elstVersion = stream.ReadByte();
                Skip(stream, 3);
                uint edits = ReadUInt32(stream);
                for (uint i = 0; i < edits; i++)
                {
                    long mediaTime;
                    if (elstVersion == 1)
                    {
                        Skip(stream, 8);
                        mediaTime = (long)ReadUInt64(stream);
                    }
                    else
                    {
                        Skip(stream, 4);
                        mediaTime = (int)ReadUInt32(stream);
                    }
                    Skip(stream, 4);
                    if (mediaTime >= 0) { shift = mediaTime; break; }
                }
            }

            var starts = new double[times.Count];
            for (int i = 0; i < starts.Length; i++) starts[i] = Math.Max(0, (times[i] - shift) / timescale);
            double end = (times[times.Count - 1] + last - shift) / timescale;
            return new VideoFrames(starts, end);
        }

        private struct Box
        {
            internal string Type;
            internal long Start;
            internal long End;
        }

        private static IEnumerable<Box> Children(Stream stream, Box parent)
        {
            long position = parent.Start;
            Box box;
            while (ReadBox(stream, position, parent.End, out box))
            {
                yield return box;
                position = box.End;
            }
        }

        private static bool FindBox(Stream stream, long start, long end, string type, out Box found)
        {
            long position = start;
            while (ReadBox(stream, position, end, out found))
            {
                if (found.Type == type) return true;
                position = found.End;
            }
            return false;
        }

        private static bool ReadBox(Stream stream, long position, long end, out Box box)
        {
            box = new Box();
            if (position + 8 > end) return false;
            stream.Position = position;
            ulong size = ReadUInt32(stream);
            string type = ReadType(stream);
            long header = 8;
            if (size == 1)
            {
                if (position + 16 > end) return false;
                size = ReadUInt64(stream);
                header = 16;
            }
            else if (size == 0)
            {
                size = (ulong)(end - position);
            }
            if (size < (ulong)header || size > (ulong)(end - position)) return false;
            box.Type = type;
            box.Start = position + header;
            box.End = position + (long)size;
            return true;
        }

        private static string ReadType(Stream stream)
        {
            var bytes = new byte[4];
            if (stream.Read(bytes, 0, 4) < 4) throw new EndOfStreamException();
            return Encoding.ASCII.GetString(bytes);
        }

        private static void Skip(Stream stream, int count)
        {
            stream.Position += count;
        }

        private static uint ReadUInt32(Stream stream)
        {
            var b = new byte[4];
            if (stream.Read(b, 0, 4) < 4) throw new EndOfStreamException();
            return ((uint)b[0] << 24) | ((uint)b[1] << 16) | ((uint)b[2] << 8) | b[3];
        }

        private static ulong ReadUInt64(Stream stream)
        {
            return ((ulong)ReadUInt32(stream) << 32) | ReadUInt32(stream);
        }
    }
}

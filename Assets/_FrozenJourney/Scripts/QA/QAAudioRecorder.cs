using System.IO;
using Unity.Collections;
using UnityEngine;

namespace FrozenJourney.QA
{
    /// <summary>
    /// Recording only (-fj-record-audio FILE.wav): writes the game's final audio mix to a 16-bit WAV so a
    /// screen recording of the game can carry its real sound. Samples are pulled in step with the real clock
    /// (not game time), so the track stays in sync with a video even across pauses and scene loads.
    /// While recording, Unity sends no sound to the speakers.
    /// Known limitation (bug B48): in real-time play AudioRenderer delivers samples only in step with a fixed
    /// capture frame rate, so most of the track came out silent. The gameplay video is therefore recorded
    /// from the PC's sound output by Tools/record_gameplay_video.py and this recorder is not used.
    /// </summary>
    public class QAAudioRecorder : MonoBehaviour
    {
        FileStream _fs;
        BinaryWriter _w;
        int _rate, _channels;
        long _frames;
        double _start;
        bool _on;

        void Start()
        {
            string path = QACommandLine.RecordAudioPath;
            _rate = AudioSettings.outputSampleRate;
            _channels = ChannelCount(AudioSettings.speakerMode);
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            _fs = new FileStream(path, FileMode.Create, FileAccess.Write);
            _w = new BinaryWriter(_fs);
            _w.Write(new byte[44]);   // header written on close
            _on = AudioRenderer.Start();
            _start = Time.realtimeSinceStartupAsDouble;
            Debug.Log($"[FJ] QA audio recording {(_on ? "started" : "FAILED")} at realtime={_start:0.000}s rate={_rate} channels={_channels}");
        }

        static int ChannelCount(AudioSpeakerMode m)
        {
            switch (m)
            {
                case AudioSpeakerMode.Mono: return 1;
                case AudioSpeakerMode.Quad: return 4;
                case AudioSpeakerMode.Surround: return 5;
                case AudioSpeakerMode.Mode5point1: return 6;
                case AudioSpeakerMode.Mode7point1: return 8;
                default: return 2;
            }
        }

        void LateUpdate()
        {
            if (!_on) return;
            long due = (long)((Time.realtimeSinceStartupAsDouble - _start) * _rate);
            int frames = (int)Mathf.Min(due - _frames, _rate * 2);
            if (frames <= 0) return;
            var buf = new NativeArray<float>(frames * _channels, Allocator.Temp);
            if (AudioRenderer.Render(buf))
            {
                for (int i = 0; i < buf.Length; i++) _w.Write((short)(Mathf.Clamp(buf[i], -1f, 1f) * 32767f));
            }
            else
            {
                for (int i = 0; i < buf.Length; i++) _w.Write((short)0);
            }
            _frames += frames;
            buf.Dispose();
        }

        void OnApplicationQuit() => Finish();
        void OnDestroy() => Finish();

        void Finish()
        {
            if (_w == null) return;
            if (_on) AudioRenderer.Stop();
            _on = false;
            long dataBytes = _frames * _channels * 2;
            _fs.Position = 0;
            _w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); _w.Write((int)(36 + dataBytes));
            _w.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            _w.Write(System.Text.Encoding.ASCII.GetBytes("fmt ")); _w.Write(16); _w.Write((short)1); _w.Write((short)_channels);
            _w.Write(_rate); _w.Write(_rate * _channels * 2); _w.Write((short)(_channels * 2)); _w.Write((short)16);
            _w.Write(System.Text.Encoding.ASCII.GetBytes("data")); _w.Write((int)dataBytes);
            _w.Flush(); _w.Close();
            _w = null;
            Debug.Log($"[FJ] QA audio recording saved: {_frames / (double)_rate:0.0} s");
        }
    }
}

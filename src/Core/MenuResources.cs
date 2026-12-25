using System;
using System.IO;

namespace CasualtiesUnknownPTBR.Core
{
    // Leio a mesma DLL que abriu o menu, mesmo se sobrou uma pasta Assets de outra versão.
    internal static class MenuResources
    {
        internal const string Prefix = "Aqua.Menu.";
        internal const int SampleRate = 44100;

        internal static byte[] Read(string fileName)
        {
            using var stream = typeof(MenuResources).Assembly.GetManifestResourceStream(Prefix + fileName)
                ?? throw new FileNotFoundException("Recurso ausente na DLL", fileName);
            using var reader = new BinaryReader(stream);
            int size = checked((int)stream.Length);
            var data = reader.ReadBytes(size);
            if (size == 0 || data.Length != size) throw new InvalidDataException(fileName);
            return data;
        }

        // Os dois sons já vêm em PCM mono de 32 bits. Cada quadro tem uma amostra.
        internal static float[] Samples(string source)
        {
            var data = Read(Path.ChangeExtension(source, ".pcm"));
            if (data.Length % sizeof(float) != 0) throw new InvalidDataException(source);
            if (!BitConverter.IsLittleEndian)
                for (int i = 0; i < data.Length; i += sizeof(float)) Array.Reverse(data, i, sizeof(float));
            var samples = new float[data.Length / sizeof(float)];
            Buffer.BlockCopy(data, 0, samples, 0, data.Length);
            return samples;
        }
    }
}

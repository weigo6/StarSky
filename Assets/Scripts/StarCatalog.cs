// SPDX-License-Identifier: GPL-2.0-or-later
// Catalog formats and decoding are derived from Stellarium 26.2; see NOTICE.md.

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using UnityEngine;

namespace StarSky
{
    public readonly struct CatalogStar
    {
        public readonly Vector3 Direction;
        public readonly float Magnitude;
        public readonly byte BVIndex;
        public readonly ulong GaiaId;
        public readonly uint HipId;

        public CatalogStar(Vector3 direction, float magnitude, byte bvIndex, ulong gaiaId, uint hipId)
        {
            Direction = direction;
            Magnitude = magnitude;
            BVIndex = bvIndex;
            GaiaId = gaiaId;
            HipId = hipId;
        }
    }

    public sealed class StarLayerIndex
    {
        public readonly string FilePath;
        public readonly string FileName;
        public readonly uint CatalogType;
        public readonly int Level;
        public readonly int MinMagnitudeMilli;
        public readonly int MaxMagnitudeMilli;
        public readonly uint[] ZoneSizes;
        public readonly long[] ZoneOffsets;
        public readonly short[] ZoneMinMagnitudeMilli;
        public readonly short[] ZoneMaxMagnitudeMilli;
        public readonly int RecordSize;
        public readonly long TotalStars;
        public readonly double EpochJulianDate;

        public float MinMagnitude
        {
            get { return MinMagnitudeMilli / 1000.0f; }
        }

        public float MaxMagnitude
        {
            get
            {
                return MaxMagnitudeMilli == int.MaxValue
                    ? float.PositiveInfinity
                    : MaxMagnitudeMilli / 1000.0f;
            }
        }

        public int ZoneCount
        {
            get { return ZoneSizes.Length; }
        }

        public int GlobalZoneIndex
        {
            get { return ZoneSizes.Length - 1; }
        }

        public StarLayerIndex(
            string filePath,
            string fileName,
            uint catalogType,
            int level,
            int minMagnitudeMilli,
            int maxMagnitudeMilli,
            uint[] zoneSizes,
            long[] zoneOffsets,
            short[] zoneMinMagnitudeMilli,
            short[] zoneMaxMagnitudeMilli,
            int recordSize,
            long totalStars,
            double epochJulianDate = 2451545.0)
        {
            FilePath = filePath;
            FileName = fileName;
            CatalogType = catalogType;
            Level = level;
            MinMagnitudeMilli = minMagnitudeMilli;
            MaxMagnitudeMilli = maxMagnitudeMilli;
            ZoneSizes = zoneSizes;
            ZoneOffsets = zoneOffsets;
            ZoneMinMagnitudeMilli = zoneMinMagnitudeMilli;
            ZoneMaxMagnitudeMilli = zoneMaxMagnitudeMilli;
            RecordSize = recordSize;
            TotalStars = totalStars;
            EpochJulianDate = epochJulianDate;
        }

        public bool TryGetZoneMagnitudeRange(int zoneIndex, out float minMagnitude, out float maxMagnitude)
        {
            if (ZoneMinMagnitudeMilli == null ||
                ZoneMaxMagnitudeMilli == null ||
                zoneIndex < 0 ||
                zoneIndex >= ZoneMinMagnitudeMilli.Length ||
                zoneIndex >= ZoneMaxMagnitudeMilli.Length ||
                ZoneSizes[zoneIndex] == 0)
            {
                minMagnitude = float.NegativeInfinity;
                maxMagnitude = float.PositiveInfinity;
                return false;
            }

            minMagnitude = ZoneMinMagnitudeMilli[zoneIndex] / 1000.0f;
            maxMagnitude = ZoneMaxMagnitudeMilli[zoneIndex] / 1000.0f;
            return true;
        }
    }

    public readonly struct StarZoneReadResult
    {
        public readonly List<CatalogStar> Stars;
        public readonly uint LoadedRecordCount;
        public readonly bool ReachedEndOfZone;

        public StarZoneReadResult(
            List<CatalogStar> stars,
            uint loadedRecordCount,
            bool reachedEndOfZone)
        {
            Stars = stars;
            LoadedRecordCount = loadedRecordCount;
            ReachedEndOfZone = reachedEndOfZone;
        }
    }

    public static class StarCatalog
    {
        private const double GaiaRuntimeJdEpoch = 2451545.0;
        private const uint GaiaRuntimeMagic = 0x31434753; // ASCII "SGC1" in little endian.
        private const ushort GaiaRuntimeMajorVersion = 1;
        private const int GaiaRuntimeHeaderSize = 80;
        private const int GaiaRuntimeIndexSize = 16;
        private const int GaiaRuntimeRecordSize = 12;
        private const double UInt32Turns = 4294967296.0;
        public static List<StarLayerIndex> LoadGaiaRuntimeCatalogIndexes(
            string catalogDirectory,
            float maxMagnitude,
            Action<string> log = null,
            string expectedDatasetId = null,
            bool requireAtLeastOneLayer = true)
        {
            if (string.IsNullOrEmpty(catalogDirectory))
                throw new ArgumentException("Catalog directory is required.", nameof(catalogDirectory));

            string manifestPath = Path.Combine(catalogDirectory, "gaiaRuntimeCatalog.json");
            if (!File.Exists(manifestPath))
                throw new FileNotFoundException("Missing Gaia J2000 runtime catalog manifest.", manifestPath);

            GaiaRuntimeManifest manifest = JsonUtility.FromJson<GaiaRuntimeManifest>(File.ReadAllText(manifestPath));
            if (manifest == null || manifest.catalogs == null || manifest.catalogs.Length == 0)
                throw new InvalidDataException("Gaia J2000 runtime manifest has no catalogs: " + manifestPath);
            if (manifest.version != GaiaRuntimeMajorVersion)
                throw new InvalidDataException("Unsupported Gaia J2000 runtime manifest version: " + manifest.version);
            if (!string.IsNullOrEmpty(expectedDatasetId) &&
                !string.Equals(manifest.datasetId, expectedDatasetId, StringComparison.Ordinal))
            {
                throw new InvalidDataException(string.Format(
                    "Expected Gaia runtime dataset '{0}', but {1} declares '{2}'.",
                    expectedDatasetId,
                    manifestPath,
                    string.IsNullOrEmpty(manifest.datasetId) ? "<missing>" : manifest.datasetId));
            }

            string catalogRoot = Path.GetFullPath(catalogDirectory)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            var indexes = new List<StarLayerIndex>(manifest.catalogs.Length);
            for (int i = 0; i < manifest.catalogs.Length; i++)
            {
                GaiaRuntimeManifestEntry entry = manifest.catalogs[i];
                if (entry == null || string.IsNullOrEmpty(entry.fileName))
                    continue;
                if (entry.magRange != null && entry.magRange.Length > 0 && entry.magRange[0] > maxMagnitude + 0.001f)
                    continue;

                if (!string.Equals(Path.GetExtension(entry.fileName), ".sgc", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Runtime catalog entries must reference .sgc files: " + entry.fileName);

                string path = Path.GetFullPath(Path.Combine(catalogRoot, entry.fileName));
                if (!path.StartsWith(catalogRoot, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Runtime catalog entry escapes the configured directory: " + entry.fileName);
                if (!File.Exists(path))
                    throw new FileNotFoundException("Missing J2000 runtime catalog.", path);

                StarLayerIndex index = LoadGaiaRuntimeCatalogIndex(path);
                if (index.MinMagnitude > maxMagnitude + 0.001f)
                    continue;
                indexes.Add(index);
                log?.Invoke(string.Format(
                    "Indexed {0:n0} J2000 runtime stars from {1} (level {2}, zones {3:n0}, mag_min {4:0.00}).",
                    index.TotalStars,
                    index.FileName,
                    index.Level,
                    index.ZoneCount,
                    index.MinMagnitude));
            }

            indexes.Sort((left, right) => left.Level.CompareTo(right.Level));
            if (requireAtLeastOneLayer && indexes.Count == 0)
                throw new InvalidDataException("The runtime catalog contains no layers within the configured magnitude limit.");
            return indexes;
        }

        public static List<CatalogStar> LoadZone(
            StarLayerIndex layer,
            int zoneIndex,
            float maxMagnitude,
            int maxStars = 0)
        {
            return LoadZoneRange(layer, zoneIndex, 0, maxMagnitude, maxStars).Stars;
        }

        public static StarZoneReadResult LoadZoneRange(
            StarLayerIndex layer,
            int zoneIndex,
            uint startRecordIndex,
            float maxMagnitude,
            int maxStars = 0,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (layer == null)
                throw new ArgumentNullException(nameof(layer));
            if (zoneIndex < 0 || zoneIndex >= layer.ZoneSizes.Length)
                throw new ArgumentOutOfRangeException(nameof(zoneIndex));

            uint count = layer.ZoneSizes[zoneIndex];
            if (startRecordIndex > count)
                throw new ArgumentOutOfRangeException(nameof(startRecordIndex));

            uint remainingCount = count - startRecordIndex;
            int countCapacity = remainingCount > int.MaxValue ? int.MaxValue : (int)remainingCount;
            int initialCapacity = maxStars > 0 ? Math.Min(maxStars, countCapacity) : Math.Min(countCapacity, 65536);
            var stars = new List<CatalogStar>(initialCapacity);
            if (remainingCount == 0)
                return new StarZoneReadResult(stars, startRecordIndex, true);

            uint loadedRecordCount = startRecordIndex;

            using (FileStream stream = File.OpenRead(layer.FilePath))
            using (var reader = new BinaryReader(stream))
            {
                stream.Position = layer.ZoneOffsets[zoneIndex] + startRecordIndex * (long)layer.RecordSize;
                for (uint i = startRecordIndex; i < count; i++)
                {
                    // A bounded periodic check keeps obsolete panning requests responsive
                    // without adding a cancellation call to every decoded star.
                    if (((i - startRecordIndex) & 255u) == 0u)
                        cancellationToken.ThrowIfCancellationRequested();
                    CatalogStar star = ReadGaiaRuntimeStar(reader);
                    if (star.Magnitude > maxMagnitude)
                        break;

                    stars.Add(star);
                    loadedRecordCount = i + 1;
                    if (maxStars > 0 && stars.Count >= maxStars)
                        break;
                }
            }

            cancellationToken.ThrowIfCancellationRequested();

            return new StarZoneReadResult(
                stars,
                loadedRecordCount,
                loadedRecordCount >= count);
        }

        public static float[] BuildDensityMap(
            IReadOnlyList<StarLayerIndex> indexes,
            int width,
            int height,
            float minMagnitude,
            float maxMagnitude,
            Action<string> log = null)
        {
            if (width <= 0 || height <= 0)
                throw new ArgumentOutOfRangeException("Density map dimensions must be positive.");

            var density = new float[width * height];
            for (int layerIndex = 0; layerIndex < indexes.Count; layerIndex++)
            {
                StarLayerIndex layer = indexes[layerIndex];
                if (layer.MinMagnitude > maxMagnitude + 0.001f)
                    continue;

                long accepted = 0;
                using (FileStream stream = File.OpenRead(layer.FilePath))
                using (var reader = new BinaryReader(stream))
                {
                    for (int zone = 0; zone < layer.ZoneSizes.Length; zone++)
                    {
                        uint count = layer.ZoneSizes[zone];
                        if (count == 0)
                            continue;

                        stream.Position = layer.ZoneOffsets[zone];
                        for (uint i = 0; i < count; i++)
                        {
                            CatalogStar star = ReadGaiaRuntimeStar(reader);
                            if (star.Magnitude < minMagnitude || star.Magnitude > maxMagnitude)
                                continue;

                            AddDensitySample(density, width, height, star);
                            accepted++;
                        }
                    }
                }

                log?.Invoke(string.Format(
                    "Accumulated {0:n0} density stars from {1}.",
                    accepted,
                    layer.FileName));
            }

            return density;
        }

        public static Color[] BuildUnresolvedStarRadianceMap(
            IReadOnlyList<StarLayerIndex> indexes,
            int width,
            int height,
            float pointCutoffMagnitude,
            float magnitudeBlendWidth,
            float maxMagnitude,
            float angularBlurDegrees,
            Action<string> log = null)
        {
            if (indexes == null)
                throw new ArgumentNullException(nameof(indexes));
            if (width <= 0 || height <= 0)
                throw new ArgumentOutOfRangeException("Radiance map dimensions must be positive.");
            if (maxMagnitude < pointCutoffMagnitude - magnitudeBlendWidth)
                throw new ArgumentOutOfRangeException(nameof(maxMagnitude));

            var accumulatedFlux = new Vector3[width * height];
            Vector3[] colorLookup = BuildRadianceColorLookup();
            float[] fluxLookup = BuildMagnitudeFluxLookup(pointCutoffMagnitude, magnitudeBlendWidth);
            float transitionStartMagnitude = pointCutoffMagnitude - Mathf.Max(0.0001f, magnitudeBlendWidth);

            for (int layerIndex = 0; layerIndex < indexes.Count; layerIndex++)
            {
                StarLayerIndex layer = indexes[layerIndex];
                if (layer.MinMagnitude > maxMagnitude + 0.001f)
                    continue;

                long accepted = 0;
                using (FileStream stream = File.OpenRead(layer.FilePath))
                using (var reader = new BinaryReader(stream))
                {
                    for (int zone = 0; zone < layer.ZoneSizes.Length; zone++)
                    {
                        uint count = layer.ZoneSizes[zone];
                        if (count == 0)
                            continue;

                        stream.Position = layer.ZoneOffsets[zone];
                        for (uint i = 0; i < count; i++)
                        {
                            CatalogStar star = ReadGaiaRuntimeStar(reader);
                            if (star.Magnitude > maxMagnitude)
                                break;
                            if (star.Magnitude < transitionStartMagnitude)
                                continue;

                            AddRadianceFluxSample(
                                accumulatedFlux,
                                width,
                                height,
                                star,
                                colorLookup,
                                fluxLookup);
                            accepted++;
                        }
                    }
                }

                log?.Invoke(string.Format(
                    "Accumulated {0:n0} unresolved-star radiance samples from {1}.",
                    accepted,
                    layer.FileName));
            }

            ConvertAccumulatedFluxToRadiance(accumulatedFlux, width, height);
            Vector3[] blurredRadiance = BlurEquirectangularRadiance(
                accumulatedFlux,
                width,
                height,
                Mathf.Max(0.0f, angularBlurDegrees));

            var pixels = new Color[blurredRadiance.Length];
            float peakLuminance = 0.0f;
            double meanLuminance = 0.0;
            for (int i = 0; i < blurredRadiance.Length; i++)
            {
                Vector3 value = blurredRadiance[i];
                value.x = Mathf.Max(0.0f, value.x);
                value.y = Mathf.Max(0.0f, value.y);
                value.z = Mathf.Max(0.0f, value.z);
                pixels[i] = new Color(value.x, value.y, value.z, 1.0f);

                float luminance = value.x * 0.2126f + value.y * 0.7152f + value.z * 0.0722f;
                peakLuminance = Mathf.Max(peakLuminance, luminance);
                meanLuminance += luminance;
            }

            meanLuminance /= Math.Max(1, blurredRadiance.Length);
            log?.Invoke(string.Format(
                "Built {0}x{1} unresolved-star radiance map: mean {2:0.000000}, peak {3:0.000000} cd/m^2-equivalent, blur sigma {4:0.00} deg.",
                width,
                height,
                meanLuminance,
                peakLuminance,
                angularBlurDegrees));
            return pixels;
        }

        private static StarLayerIndex LoadGaiaRuntimeCatalogIndex(string path)
        {
            using (FileStream stream = File.OpenRead(path))
            using (var reader = new BinaryReader(stream))
            {
                uint magic = reader.ReadUInt32();
                ushort major = reader.ReadUInt16();
                reader.ReadUInt16(); // minor
                uint headerSize = reader.ReadUInt32();
                reader.ReadInt32(); // layer id, informational.
                int level = reader.ReadInt32();
                uint recordStride = reader.ReadUInt32();
                uint zoneCountRaw = reader.ReadUInt32();
                double epoch = reader.ReadDouble();
                float minMagnitude = reader.ReadSingle();
                float maxMagnitude = reader.ReadSingle();
                ulong totalStarsRaw = reader.ReadUInt64();
                ulong indexOffsetRaw = reader.ReadUInt64();
                ulong dataOffsetRaw = reader.ReadUInt64();
                uint flags = reader.ReadUInt32();
                reader.ReadUInt32(); // reserved.
                reader.ReadUInt32(); // reserved.

                if (magic != GaiaRuntimeMagic)
                    throw new InvalidDataException("Not a Gaia J2000 Unity runtime catalog: " + path);
                if (major != GaiaRuntimeMajorVersion)
                    throw new InvalidDataException("Unsupported Gaia J2000 runtime catalog version in " + path);
                if (headerSize != GaiaRuntimeHeaderSize || recordStride != GaiaRuntimeRecordSize)
                    throw new InvalidDataException("Unexpected Gaia J2000 runtime layout in " + path);
                if (Math.Abs(epoch - GaiaRuntimeJdEpoch) > 0.5)
                    throw new InvalidDataException("Unexpected Gaia J2000 runtime epoch in " + path);
                if ((flags & 1u) == 0)
                    throw new InvalidDataException("Gaia J2000 runtime zones are not marked magnitude-sorted: " + path);

                int expectedZoneCount = GeodesicGrid.ZoneCount(level);
                if (zoneCountRaw != expectedZoneCount)
                    throw new InvalidDataException("Unexpected Gaia J2000 runtime zone count in " + path);
                if (indexOffsetRaw > long.MaxValue || dataOffsetRaw > long.MaxValue || totalStarsRaw > long.MaxValue)
                    throw new InvalidDataException("Gaia J2000 runtime catalog exceeds supported file offsets: " + path);

                int zoneCount = (int)zoneCountRaw;
                long indexOffset = (long)indexOffsetRaw;
                long dataOffset = (long)dataOffsetRaw;
                long totalStars = (long)totalStarsRaw;
                if (indexOffset != GaiaRuntimeHeaderSize || dataOffset != indexOffset + zoneCount * (long)GaiaRuntimeIndexSize)
                    throw new InvalidDataException("Gaia J2000 runtime index offsets are inconsistent in " + path);
                if (stream.Length < dataOffset + totalStars * GaiaRuntimeRecordSize)
                    throw new EndOfStreamException("Truncated Gaia J2000 runtime catalog: " + path);

                stream.Position = indexOffset;
                var zoneSizes = new uint[zoneCount];
                var zoneOffsets = new long[zoneCount];
                var zoneMinMagnitudeMilli = new short[zoneCount];
                var zoneMaxMagnitudeMilli = new short[zoneCount];
                long countedStars = 0;
                for (int zone = 0; zone < zoneCount; zone++)
                {
                    ulong relativeOffset = reader.ReadUInt64();
                    uint count = reader.ReadUInt32();
                    short zoneMinMagnitude = reader.ReadInt16();
                    short zoneMaxMagnitude = reader.ReadInt16();
                    if (relativeOffset > long.MaxValue || dataOffset + (long)relativeOffset < dataOffset)
                        throw new InvalidDataException("Gaia J2000 runtime zone offset overflow in " + path);
                    zoneSizes[zone] = count;
                    zoneOffsets[zone] = dataOffset + (long)relativeOffset;
                    zoneMinMagnitudeMilli[zone] = zoneMinMagnitude;
                    zoneMaxMagnitudeMilli[zone] = zoneMaxMagnitude;
                    countedStars += count;
                }
                if (countedStars != totalStars)
                    throw new InvalidDataException("Gaia J2000 runtime zone counts do not cover the data in " + path);

                return new StarLayerIndex(
                    path,
                    Path.GetFileName(path),
                    uint.MaxValue,
                    level,
                    Mathf.RoundToInt(minMagnitude * 1000.0f),
                    Mathf.RoundToInt(maxMagnitude * 1000.0f),
                    zoneSizes,
                    zoneOffsets,
                    zoneMinMagnitudeMilli,
                    zoneMaxMagnitudeMilli,
                    GaiaRuntimeRecordSize,
                    totalStars,
                    epoch);
            }
        }

        private static Vector3[] BuildRadianceColorLookup()
        {
            var lookup = new Vector3[128];
            for (int i = 0; i < lookup.Length; i++)
            {
                Color32 color = ToneAndColor.ColorForBVIndex((byte)i);
                lookup[i] = new Vector3(color.r / 255.0f, color.g / 255.0f, color.b / 255.0f);
            }
            return lookup;
        }

        private static float[] BuildMagnitudeFluxLookup(
            float pointCutoffMagnitude,
            float magnitudeBlendWidth)
        {
            const int minMagnitudeMilli = -5000;
            const int maxMagnitudeMilli = 30000;
            var lookup = new float[maxMagnitudeMilli - minMagnitudeMilli + 1];
            for (int i = 0; i < lookup.Length; i++)
            {
                float magnitude = (i + minMagnitudeMilli) * 0.001f;
                float unresolvedWeight = StarSkyRenderer.ComputeUnresolvedMagnitudeWeight(
                    magnitude,
                    pointCutoffMagnitude,
                    magnitudeBlendWidth);
                lookup[i] = Mathf.Pow(10.0f, -0.4f * magnitude) * unresolvedWeight;
            }
            return lookup;
        }

        private static float LookupMagnitudeFlux(float magnitude, float[] lookup)
        {
            const int minMagnitudeMilli = -5000;
            int magnitudeMilli = Mathf.RoundToInt(magnitude * 1000.0f);
            int index = Mathf.Clamp(magnitudeMilli - minMagnitudeMilli, 0, lookup.Length - 1);
            return lookup[index];
        }

        private static void AddRadianceFluxSample(
            Vector3[] accumulatedFlux,
            int width,
            int height,
            CatalogStar star,
            Vector3[] colorLookup,
            float[] fluxLookup)
        {
            Vector3 direction = star.Direction;
            float ra = Mathf.Atan2(direction.y, direction.x);
            if (ra < 0.0f)
                ra += Mathf.PI * 2.0f;
            float dec = Mathf.Asin(Mathf.Clamp(direction.z, -1.0f, 1.0f));

            int x = Mathf.Clamp((int)(ra / (Mathf.PI * 2.0f) * width), 0, width - 1);
            int y = Mathf.Clamp((int)((dec / Mathf.PI + 0.5f) * height), 0, height - 1);
            float flux = LookupMagnitudeFlux(star.Magnitude, fluxLookup);
            int pixelIndex = y * width + x;
            accumulatedFlux[pixelIndex] += colorLookup[Mathf.Clamp(star.BVIndex, 0, 127)] * flux;
        }

        private static void ConvertAccumulatedFluxToRadiance(Vector3[] accumulatedFlux, int width, int height)
        {
            double longitudeStep = Math.PI * 2.0 / width;
            double squareArcminutesPerSteradian = Math.Pow(180.0 * 60.0 / Math.PI, 2.0);
            double surfaceBrightnessFluxToLuminance =
                2.0 * 2025000.0 * 3600.0 * Math.Pow(10.0, -0.4 * 12.12331);

            for (int y = 0; y < height; y++)
            {
                double dec0 = -Math.PI * 0.5 + Math.PI * y / height;
                double dec1 = -Math.PI * 0.5 + Math.PI * (y + 1) / height;
                double solidAngle = longitudeStep * (Math.Sin(dec1) - Math.Sin(dec0));
                double areaSquareArcminutes = Math.Max(
                    1e-12,
                    solidAngle * squareArcminutesPerSteradian);
                float radianceScale = (float)(surfaceBrightnessFluxToLuminance / areaSquareArcminutes);
                int rowOffset = y * width;
                for (int x = 0; x < width; x++)
                    accumulatedFlux[rowOffset + x] *= radianceScale;
            }
        }

        private static Vector3[] BlurEquirectangularRadiance(
            Vector3[] source,
            int width,
            int height,
            float angularSigmaDegrees)
        {
            if (angularSigmaDegrees <= 0.0001f)
                return source;

            var horizontal = new Vector3[source.Length];
            var output = new Vector3[source.Length];
            float longitudeDegreesPerPixel = 360.0f / width;
            float latitudeDegreesPerPixel = 180.0f / height;

            for (int y = 0; y < height; y++)
            {
                float latitude = -90.0f + (y + 0.5f) * latitudeDegreesPerPixel;
                float cosLatitude = Mathf.Max(
                    0.000001f,
                    Mathf.Abs(Mathf.Cos(latitude * Mathf.Deg2Rad)));
                float sigmaPixels = angularSigmaDegrees / (longitudeDegreesPerPixel * cosLatitude);
                int requestedRadius = Mathf.Max(1, Mathf.CeilToInt(sigmaPixels * 3.0f));
                bool coversFullRow = requestedRadius >= Mathf.Max(1, width / 2);
                int kernelStart = coversFullRow ? -(width / 2) : -requestedRadius;
                int kernelLength = coversFullRow ? width : requestedRadius * 2 + 1;
                var kernel = new float[kernelLength];
                float kernelSum = 0.0f;
                for (int kernelIndex = 0; kernelIndex < kernelLength; kernelIndex++)
                {
                    int k = kernelStart + kernelIndex;
                    float normalized = k / Mathf.Max(0.0001f, sigmaPixels);
                    float weight = Mathf.Exp(-0.5f * normalized * normalized);
                    kernel[kernelIndex] = weight;
                    kernelSum += weight;
                }

                int rowOffset = y * width;
                for (int x = 0; x < width; x++)
                {
                    Vector3 sum = Vector3.zero;
                    for (int kernelIndex = 0; kernelIndex < kernelLength; kernelIndex++)
                    {
                        int sampleX = PositiveModulo(x + kernelStart + kernelIndex, width);
                        sum += source[rowOffset + sampleX] * kernel[kernelIndex];
                    }
                    horizontal[rowOffset + x] = sum / Mathf.Max(0.0001f, kernelSum);
                }
            }

            float verticalSigmaPixels = angularSigmaDegrees / latitudeDegreesPerPixel;
            int verticalRadius = Mathf.Clamp(Mathf.CeilToInt(verticalSigmaPixels * 3.0f), 1, 64);
            var verticalKernel = new float[verticalRadius * 2 + 1];
            for (int k = -verticalRadius; k <= verticalRadius; k++)
            {
                float normalized = k / Mathf.Max(0.0001f, verticalSigmaPixels);
                verticalKernel[k + verticalRadius] = Mathf.Exp(-0.5f * normalized * normalized);
            }

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Vector3 sum = Vector3.zero;
                    float weightSum = 0.0f;
                    for (int k = -verticalRadius; k <= verticalRadius; k++)
                    {
                        int sampleX = x;
                        int sampleY = y + k;
                        RemapAcrossEquirectangularPoles(
                            ref sampleX,
                            ref sampleY,
                            width,
                            height);
                        float sampleLatitude = -90.0f + (sampleY + 0.5f) * latitudeDegreesPerPixel;
                        float solidAngleWeight = Mathf.Max(0.000001f, Mathf.Cos(sampleLatitude * Mathf.Deg2Rad));
                        float weight = verticalKernel[k + verticalRadius] * solidAngleWeight;
                        sum += horizontal[sampleY * width + sampleX] * weight;
                        weightSum += weight;
                    }
                    output[y * width + x] = sum / Mathf.Max(0.0001f, weightSum);
                }
            }

            EnforceEquirectangularPolarContinuity(
                output,
                width,
                height,
                angularSigmaDegrees);
            PreserveSphericalRadianceIntegral(source, output, width, height);
            return output;
        }

        private static int PositiveModulo(int value, int modulus)
        {
            if (modulus <= 0)
                return 0;
            int result = value % modulus;
            return result < 0 ? result + modulus : result;
        }

        private static void RemapAcrossEquirectangularPoles(
            ref int x,
            ref int y,
            int width,
            int height)
        {
            if (height <= 1)
            {
                y = 0;
                x = PositiveModulo(x, width);
                return;
            }

            while (y < 0 || y >= height)
            {
                if (y < 0)
                    y = -y - 1;
                else
                    y = height * 2 - y - 1;
                x += width / 2;
            }

            x = PositiveModulo(x, width);
        }

        private static void EnforceEquirectangularPolarContinuity(
            Vector3[] radiance,
            int width,
            int height,
            float angularSigmaDegrees)
        {
            if (width <= 0 || height <= 0)
                return;

            float latitudeDegreesPerPixel = 180.0f / height;
            float polarCapDegrees = Mathf.Max(
                latitudeDegreesPerPixel,
                angularSigmaDegrees * 3.0f);

            for (int y = 0; y < height; y++)
            {
                float distanceFromPoleDegrees =
                    Mathf.Min(y, height - 1 - y) * latitudeDegreesPerPixel;
                if (distanceFromPoleDegrees >= polarCapDegrees)
                    continue;

                int rowOffset = y * width;
                Vector3 rowMean = Vector3.zero;
                for (int x = 0; x < width; x++)
                    rowMean += radiance[rowOffset + x];
                rowMean /= Mathf.Max(1, width);

                float detailWeight = distanceFromPoleDegrees / polarCapDegrees;
                detailWeight = detailWeight * detailWeight * (3.0f - 2.0f * detailWeight);
                for (int x = 0; x < width; x++)
                {
                    int index = rowOffset + x;
                    radiance[index] = Vector3.Lerp(rowMean, radiance[index], detailWeight);
                }
            }
        }

        private static void PreserveSphericalRadianceIntegral(
            Vector3[] source,
            Vector3[] filtered,
            int width,
            int height)
        {
            Vector3 sourceIntegral = Vector3.zero;
            Vector3 filteredIntegral = Vector3.zero;
            float latitudeDegreesPerPixel = 180.0f / height;

            for (int y = 0; y < height; y++)
            {
                float latitude = -90.0f + (y + 0.5f) * latitudeDegreesPerPixel;
                float solidAngleWeight = Mathf.Max(
                    0.000001f,
                    Mathf.Cos(latitude * Mathf.Deg2Rad));
                int rowOffset = y * width;
                for (int x = 0; x < width; x++)
                {
                    int index = rowOffset + x;
                    sourceIntegral += source[index] * solidAngleWeight;
                    filteredIntegral += filtered[index] * solidAngleWeight;
                }
            }

            Vector3 scale = new Vector3(
                filteredIntegral.x > 0.0f ? sourceIntegral.x / filteredIntegral.x : 1.0f,
                filteredIntegral.y > 0.0f ? sourceIntegral.y / filteredIntegral.y : 1.0f,
                filteredIntegral.z > 0.0f ? sourceIntegral.z / filteredIntegral.z : 1.0f);
            for (int i = 0; i < filtered.Length; i++)
                filtered[i] = Vector3.Scale(filtered[i], scale);
        }

        private static void AddDensitySample(float[] density, int width, int height, CatalogStar star)
        {
            Vector3 direction = star.Direction.normalized;
            float ra = Mathf.Atan2(direction.y, direction.x);
            if (ra < 0.0f)
                ra += Mathf.PI * 2.0f;
            float dec = Mathf.Asin(Mathf.Clamp(direction.z, -1.0f, 1.0f));

            int x = Mathf.Clamp((int)(ra / (Mathf.PI * 2.0f) * width), 0, width - 1);
            int y = Mathf.Clamp((int)((dec / Mathf.PI + 0.5f) * height), 0, height - 1);
            float weight = Mathf.Pow(10.0f, -0.4f * (star.Magnitude - 9.0f));
            density[y * width + x] += Mathf.Clamp(weight, 0.001f, 8.0f);
        }

        [Serializable]
        private sealed class GaiaRuntimeManifest
        {
            public int version;
            public string datasetId;
            public GaiaRuntimeManifestEntry[] catalogs;
        }

        [Serializable]
        private sealed class GaiaRuntimeManifestEntry
        {
            public string fileName;
            public float[] magRange;
        }

        private static CatalogStar ReadGaiaRuntimeStar(BinaryReader reader)
        {
            uint raTurn = reader.ReadUInt32();
            int sinDecEncoded = reader.ReadInt32();
            short vMagMilli = reader.ReadInt16();
            byte bvIndex = reader.ReadByte();
            reader.ReadByte(); // flags, currently astrometry_mode in the low two bits.

            double ra = raTurn / UInt32Turns * (Math.PI * 2.0);
            double sinDec = Math.Max(-1.0, Math.Min(1.0, sinDecEncoded / 2147483647.0));
            double cosDec = Math.Sqrt(Math.Max(0.0, 1.0 - sinDec * sinDec));
            var direction = new Vector3(
                (float)(cosDec * Math.Cos(ra)),
                (float)(cosDec * Math.Sin(ra)),
                (float)sinDec);
            return new CatalogStar(direction, vMagMilli / 1000.0f, bvIndex, 0, 0);
        }

    }
}

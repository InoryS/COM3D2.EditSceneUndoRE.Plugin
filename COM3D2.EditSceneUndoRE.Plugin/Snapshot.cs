using System;
using System.Collections.Generic;
using ColorId = MaidParts.PARTS_COLOR;
using PartsColor = MaidParts.PartsColor;

namespace COM3D2.EditSceneUndoRE.Plugin;

internal sealed class Snapshot
{
    // The same named properties have different indices across game releases.
    private static readonly MPN NullProp = (MPN)Enum.Parse(typeof(MPN), nameof(MPN.null_mpn));
    private static readonly ColorId NoColor = (ColorId)Enum.Parse(typeof(ColorId), nameof(ColorId.NONE));
    private static readonly ColorId MaxColor = (ColorId)Enum.Parse(typeof(ColorId), nameof(ColorId.MAX));
    private static readonly MPN[] PropIds = Array.FindAll((MPN[])Enum.GetValues(typeof(MPN)), id => id != NullProp);
    private static readonly ColorId[] ColorIds = Array.FindAll((ColorId[])Enum.GetValues(typeof(ColorId)),
        id => id != NoColor && id != MaxColor);

    private readonly Property[] props = new Property[PropIds.Length];
    private readonly PartsColor[] colors = new PartsColor[ColorIds.Length];
#if COM3D25_UNITY_2022
    private readonly bool crcBody;
#endif

    internal Snapshot(Maid maid)
    {
#if COM3D25_UNITY_2022
        crcBody = maid.IsCrcBody;
#endif
        for (int i = 0; i < PropIds.Length; i++)
        {
            MaidProp prop = maid.GetProp(PropIds[i]);
            if (prop != null) props[i] = new Property(prop);
        }
        for (int i = 0; i < ColorIds.Length; i++)
            colors[i] = maid.Parts.GetPartsColor(ColorIds[i]);
    }

    internal bool CompatibleWith(Maid maid)
    {
#if COM3D25_UNITY_2022
        return crcBody == maid.IsCrcBody;
#else
        return true;
#endif
    }

    internal bool Matches(Maid maid)
    {
        for (int i = 0; i < PropIds.Length; i++)
            if (!props[i].Matches(maid.GetProp(PropIds[i]))) return false;
        for (int i = 0; i < ColorIds.Length; i++)
            if (!SameColor(colors[i], maid.Parts.GetPartsColor(ColorIds[i]))) return false;
        return true;
    }

    internal bool Apply(Maid maid)
    {
        bool baseChanged = false;
        bool menuChanged = false;
        bool hasTemporary = false;
        for (int i = 0; i < PropIds.Length; i++)
        {
            MPN id = PropIds[i];
            MaidProp live = maid.GetProp(id);
            if (live == null || props[i].Matches(live)) continue;
            baseChanged |= props[i].RestoreBase(maid, id, live);
            menuChanged |= live.type == 3;
            hasTemporary |= props[i].HasTemporary;
        }
        if (baseChanged) maid.AllProcProp();

        // ProcItem processes temporary values first and permanent values last. Apply
        // overlays separately so a restored base item cannot overwrite a costume.
        if (hasTemporary || menuChanged)
        {
            bool overlayChanged = false;
            for (int i = 0; i < PropIds.Length; i++)
            {
                if (props[i].HasTemporary) overlayChanged |= props[i].RestoreTemporary(maid, PropIds[i]);
            }
            if (overlayChanged) maid.AllProcProp();
        }
        for (int i = 0; i < ColorIds.Length; i++)
        {
            if (!SameColor(colors[i], maid.Parts.GetPartsColor(ColorIds[i])))
                maid.Parts.SetPartsColor(ColorIds[i], colors[i]);
        }
        return menuChanged;
    }

    private static bool SameColor(PartsColor a, PartsColor b) =>
        a.m_bUse == b.m_bUse && a.m_nMainHue == b.m_nMainHue &&
        a.m_nMainChroma == b.m_nMainChroma && a.m_nMainBrightness == b.m_nMainBrightness &&
        a.m_nMainContrast == b.m_nMainContrast && a.m_nShadowRate == b.m_nShadowRate &&
        a.m_nShadowHue == b.m_nShadowHue && a.m_nShadowChroma == b.m_nShadowChroma &&
        a.m_nShadowBrightness == b.m_nShadowBrightness && a.m_nShadowContrast == b.m_nShadowContrast;

    private readonly struct Property
    {
        private readonly int type;
        private readonly int value;
        private readonly int? temporaryValue;
        private readonly string file;
        private readonly int rid;
        private readonly string temporaryFile;
        private readonly int temporaryRid;
        private readonly bool noScale;
        private readonly MaidProp details;

        public Property(MaidProp source)
        {
            type = source.type;
            value = source.value;
            temporaryValue = source.boTempExecuted ? source.temp_value : null;
            file = source.strFileName;
            rid = source.nFileNameRID;
            temporaryFile = source.strTempFileName;
            temporaryRid = source.nTempFileNameRID;
            noScale = source.bNoScale;
            details = null;
            // SetProp clears these collections. Keep independent copies for items
            // with extra data. MaidProp.CopyTo recalculates RIDs in COM3D2.5.
            if (type == 3 && (source.listSubProp?.Count > 0 || source.m_dicTBodySkinPos.Count > 0 ||
                source.m_dicTBodyAttachPos.Count > 0 || source.m_dicMaterialProp.Count > 0 ||
                source.m_dicBoneLength.Count > 0))
            {
                details = CopyDetails(source);
            }
        }

        private static MaidProp CopyDetails(MaidProp source)
        {
            var copy = new MaidProp
            {
                idx = source.idx, name = source.name, type = source.type,
                strFileName = source.strFileName, nFileNameRID = source.nFileNameRID
            };
            if (source.listSubProp != null)
            {
                copy.listSubProp = new List<SubProp>(source.listSubProp.Count);
                foreach (var sub in source.listSubProp)
                {
                    copy.listSubProp.Add(sub == null ? null : new SubProp
                    {
                        strFileName = sub.strFileName,
                        nFileNameRID = sub.nFileNameRID,
                        fTexMulAlpha = sub.fTexMulAlpha
                    });
                }
            }
            foreach (var pair in source.m_dicTBodySkinPos)
                copy.m_dicTBodySkinPos.Add(pair.Key, new(pair.Value.Key, new BoneAttachPos(pair.Value.Value)));
            foreach (var pair in source.m_dicMaterialProp)
                copy.m_dicMaterialProp.Add(pair.Key, new(pair.Value.Key, new MatPropSave(pair.Value.Value)));
            foreach (var pair in source.m_dicBoneLength)
                copy.m_dicBoneLength.Add(pair.Key, new(pair.Value.Key, new Dictionary<string, float>(pair.Value.Value)));
            foreach (var pair in source.m_dicTBodyAttachPos)
            {
                var points = new Dictionary<string, KeyValuePair<int, VtxAttachPos>>();
                foreach (var point in pair.Value)
                    points.Add(point.Key, new(point.Value.Key, new VtxAttachPos(point.Value.Value)));
                copy.m_dicTBodyAttachPos.Add(pair.Key, points);
            }
            return copy;
        }

        public bool HasTemporary => temporaryValue.HasValue || !string.IsNullOrEmpty(temporaryFile);

        public bool Matches(MaidProp live)
        {
            if (live == null) return type == 0;
            if (live.type != type) return false;
            if (type != 3)
                return value == live.value && temporaryValue.HasValue == live.boTempExecuted &&
                       (!temporaryValue.HasValue || temporaryValue.Value == live.temp_value);

            return file == live.strFileName && rid == live.nFileNameRID &&
                   temporaryFile == live.strTempFileName && temporaryRid == live.nTempFileNameRID &&
                   SameSubProps(details?.listSubProp, live.listSubProp);
        }

        private static bool SameSubProps(List<SubProp> a, List<SubProp> b)
        {
            int count = a?.Count ?? 0;
            if (count != (b?.Count ?? 0)) return false;
            for (int i = 0; i < count; i++)
            {
                if (a[i]?.strFileName != b[i]?.strFileName || a[i]?.nFileNameRID != b[i]?.nFileNameRID ||
                    a[i]?.fTexMulAlpha != b[i]?.fTexMulAlpha) return false;
            }
            return true;
        }

        public bool RestoreBase(Maid maid, MPN id, MaidProp live)
        {
            if (type == 0) return false;
            if (type != 3)
            {
                if (value == live.value && temporaryValue.HasValue) return false;
                maid.SetProp(id, value);
                return true;
            }

            if (file == live.strFileName && rid == live.nFileNameRID &&
                SameSubProps(details?.listSubProp, live.listSubProp))
            {
                if (!string.IsNullOrEmpty(temporaryFile) && temporaryFile != live.strTempFileName) return false;
                maid.ResetProp(id, true);
                return true;
            }

            if (details == null)
            {
                maid.SetProp(id, file ?? string.Empty, rid, false, noScale);
                return true;
            }
#if COM3D25_UNITY_2022
            maid.SetProp(details, true);
#else
            maid.SetProp(details);
#endif
            if (details.listSubProp == null) return true;
            for (int i = 0; i < details.listSubProp.Count; i++)
            {
                SubProp sub = details.listSubProp[i];
                if (sub == null || string.IsNullOrEmpty(sub.strFileName)) continue;
                maid.SetSubProp(id, i, sub.strFileName, sub.nFileNameRID);
                maid.SubPropAlpha(id, i, sub.fTexMulAlpha);
            }
            return true;
        }

        public bool RestoreTemporary(Maid maid, MPN id)
        {
            MaidProp live = maid.GetProp(id);
            if (live == null || Matches(live)) return false;
            if (temporaryValue.HasValue) maid.SetProp(id, temporaryValue.Value, true);
            else maid.SetProp(id, temporaryFile, temporaryRid, true, noScale);
            return true;
        }
    }
}

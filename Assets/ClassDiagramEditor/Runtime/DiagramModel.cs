using System;
using System.Collections.Generic;

namespace ClassDiagramEditor.Core
{
    public enum ClassKind
    {
        Class,
        AbstractClass,
        Interface,
        Enum,
        Struct
    }

    public enum RelationshipKind
    {
        Inheritance,
        Realization,
        Association,
        Aggregation,
        Composition,
        Dependency
    }

    public enum UnityBaseKind
    {
        None,
        MonoBehaviour,
        ScriptableObject
    }

    public enum GenerationMode
    {
        Standard,
        Unity
    }

    public sealed class ParameterDefinition
    {
        public string Name = "value";
        public string Type = "object";
        public string DefaultValue = "";
    }

    public sealed class FieldDefinition
    {
        public string Id = Guid.NewGuid().ToString("N");
        public string Access = "private";
        public bool IsStatic;
        public bool IsReadonly;
        public bool IsConst;
        public string Name = "field";
        public string Type = "int";
        public string DefaultValue = "";

        // Unity attributes (only emitted in Unity generation mode).
        public bool SerializeField;
        public bool SerializeReference;
        public string Header = "";
        public string Tooltip = "";
        public bool RangeEnabled;
        public string RangeMin = "0";
        public string RangeMax = "1";
        public bool MinEnabled;
        public string MinValue = "0";
        public bool HideInInspector;
    }

    public sealed class PropertyDefinition
    {
        public string Id = Guid.NewGuid().ToString("N");
        public string Access = "public";
        public bool IsStatic;
        public bool IsVirtual;
        public bool IsOverride;
        public bool IsAbstract;
        public string Name = "Property";
        public string Type = "int";
        public bool HasGetter = true;
        // "", "set", "private set", "protected set", "internal set",
        // "protected internal set" or "private protected set".
        public string Setter = "set";
    }

    public sealed class MethodDefinition
    {
        public string Id = Guid.NewGuid().ToString("N");
        public string Access = "public";
        public bool IsStatic;
        public bool IsVirtual;
        public bool IsOverride;
        public bool IsAbstract;
        public string Name = "Method";
        public string ReturnType = "void";
        public List<ParameterDefinition> Parameters = new List<ParameterDefinition>();

        // Unity settings (only emitted in Unity generation mode).
        public bool IsCoroutine;
        public string ContextMenu = "";
    }

    public sealed class ClassDefinition
    {
        public string Id = Guid.NewGuid().ToString("N");
        public string Name = "NewClass";
        public string Namespace = "";
        public string Access = "public";
        public ClassKind Kind = ClassKind.Class;
        // Class-level modifiers that ClassKind cannot express
        // (kind "sealed class" / "static class", modifier lists).
        // Abstract classes use Kind == ClassKind.AbstractClass.
        public bool IsSealed;
        public bool IsStatic;
        public string BaseClass = "";
        // Comma separated interface names, e.g. "IPet, IDisposable".
        public string Interfaces = "";
        public float X = 80f;
        public float Y = 80f;
        public float Width = 230f;

        public List<FieldDefinition> Fields = new List<FieldDefinition>();
        public List<PropertyDefinition> Properties = new List<PropertyDefinition>();
        public List<MethodDefinition> Methods = new List<MethodDefinition>();
        public List<string> EnumValues = new List<string>();

        // Unity settings (only emitted in Unity generation mode).
        public UnityBaseKind UnityBase = UnityBaseKind.None;
        public List<string> LifecycleMethods = new List<string>();
        public string RequireComponent = "";
        public bool DisallowMultipleComponent;
        public bool CreateAssetMenu;
        public string CreateAssetMenuName = "";
        public string CreateAssetMenuFileName = "";
        public string AddComponentMenu = "";

        // Unknown JSON keys preserved verbatim on round-trip.
        public Dictionary<string, object> ExtensionData =
            new Dictionary<string, object>();
    }

    public sealed class RelationshipDefinition
    {
        public string Id = Guid.NewGuid().ToString("N");
        public string SourceId = "";
        public string TargetId = "";
        public RelationshipKind Kind = RelationshipKind.Association;
        public string Label = "";
    }

    public sealed class ClassDiagram
    {
        // Version 2 is the shape written by the external HTML tool
        // (kind: "class"/"abstract"/..., fromId/toId/type relationships,
        // unity.base: "mono"/"scriptable"). The importer also accepts the
        // version 1 shape written by earlier builds of this package.
        public const int CurrentVersion = 2;

        public int Version = CurrentVersion;
        public string Name = "ClassDiagram";
        public List<ClassDefinition> Classes = new List<ClassDefinition>();
        public List<RelationshipDefinition> Relationships = new List<RelationshipDefinition>();

        // Non-fatal problems found while loading (not serialized).
        public List<string> LoadWarnings = new List<string>();

        // Unknown root JSON keys preserved verbatim on round-trip.
        public Dictionary<string, object> ExtensionData =
            new Dictionary<string, object>();

        public ClassDefinition FindClass(string id)
        {
            if (string.IsNullOrEmpty(id) || Classes == null) return null;
            string trimmed = id.Trim();
            if (trimmed.Length == 0) return null;
            for (int i = 0; i < Classes.Count; i++)
            {
                ClassDefinition cls = Classes[i];
                if (cls != null && cls.Id != null &&
                    cls.Id.Trim() == trimmed)
                {
                    return cls;
                }
            }
            return null;
        }

        public ClassDefinition FindClassByName(string name)
        {
            if (string.IsNullOrEmpty(name) || Classes == null) return null;
            for (int i = 0; i < Classes.Count; i++)
            {
                ClassDefinition cls = Classes[i];
                if (cls != null && cls.Name == name) return cls;
            }
            return null;
        }

        public RelationshipDefinition FindRelationship(string id)
        {
            if (string.IsNullOrEmpty(id) || Relationships == null)
                return null;
            string trimmed = id.Trim();
            if (trimmed.Length == 0) return null;
            for (int i = 0; i < Relationships.Count; i++)
            {
                RelationshipDefinition rel = Relationships[i];
                if (rel != null && rel.Id != null &&
                    rel.Id.Trim() == trimmed)
                {
                    return rel;
                }
            }
            return null;
        }
    }

    /// <summary>One Unity lifecycle message with its exact signature.</summary>
    public sealed class LifecycleDefinition
    {
        public string Name;
        public string Parameters;
        public bool ForMonoBehaviour;
        public bool ForScriptableObject;

        public LifecycleDefinition(string name, string parameters, bool mono, bool scriptable)
        {
            Name = name;
            Parameters = parameters;
            ForMonoBehaviour = mono;
            ForScriptableObject = scriptable;
        }

        public bool AllowedFor(UnityBaseKind baseKind)
        {
            if (baseKind == UnityBaseKind.MonoBehaviour) return ForMonoBehaviour;
            if (baseKind == UnityBaseKind.ScriptableObject) return ForScriptableObject;
            return false;
        }
    }

    public static class UnityLifecycle
    {
        // Order is the order methods are emitted in generated code.
        public static readonly LifecycleDefinition[] All = new LifecycleDefinition[]
        {
            new LifecycleDefinition("Awake", "", true, true),
            new LifecycleDefinition("OnEnable", "", true, true),
            new LifecycleDefinition("Start", "", true, false),
            new LifecycleDefinition("FixedUpdate", "", true, false),
            new LifecycleDefinition("Update", "", true, false),
            new LifecycleDefinition("LateUpdate", "", true, false),
            new LifecycleDefinition("OnCollisionEnter", "Collision collision", true, false),
            new LifecycleDefinition("OnCollisionStay", "Collision collision", true, false),
            new LifecycleDefinition("OnCollisionExit", "Collision collision", true, false),
            new LifecycleDefinition("OnTriggerEnter", "Collider other", true, false),
            new LifecycleDefinition("OnTriggerStay", "Collider other", true, false),
            new LifecycleDefinition("OnTriggerExit", "Collider other", true, false),
            new LifecycleDefinition("OnGUI", "", true, false),
            new LifecycleDefinition("OnDrawGizmos", "", true, false),
            new LifecycleDefinition("OnDrawGizmosSelected", "", true, false),
            new LifecycleDefinition("OnValidate", "", true, true),
            new LifecycleDefinition("Reset", "", true, false),
            new LifecycleDefinition("OnDisable", "", true, true),
            new LifecycleDefinition("OnDestroy", "", true, true),
            new LifecycleDefinition("OnApplicationFocus", "bool hasFocus", true, false),
            new LifecycleDefinition("OnApplicationPause", "bool pauseStatus", true, false),
            new LifecycleDefinition("OnApplicationQuit", "", true, false)
        };

        public static LifecycleDefinition Find(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            for (int i = 0; i < All.Length; i++)
            {
                if (All[i].Name == name) return All[i];
            }
            return null;
        }
    }
}

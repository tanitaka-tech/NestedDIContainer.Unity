using System.Collections.Generic;
using NUnit.Framework;
using TanitakaTech.NestedDIContainer.Runtime;
using TanitakaTech.NestedDIContainer.Unity.Runtime;
using TanitakaTech.NestedDIContainer.Unity.Runtime.Core;
using UnityEngine;

namespace TanitakaTech.NestedDIContainer.Unity.Tests
{
    public class ExtensionInjectionTests
    {
        private sealed class TestScope : MonoBehaviourScope
        {
            public void SetExtensions(params ScriptableObjectExtendScope[] extensions)
            {
                _extendScopes = new List<ScriptableObjectExtendScope>(extensions);
#if USE_STATIC_DI_RESOLUTION
                _childInjectables = new List<Component>();
#endif
            }

            protected override void Construct(DependencyBinder binder) { }
        }

        private sealed class BindingExtension : ScriptableObjectExtendScope
        {
            public object Value;
            protected override void Construct(DependencyBinder binder) => binder.Bind<object>(Value);
        }

        private sealed class ReadingExtension : ScriptableObjectExtendScope
        {
            public readonly List<object> Assigned = new List<object>();
            public readonly List<object> Constructed = new List<object>();

            [Inject] public object Dependency { set => Assigned.Add(value); }
#if USE_INJECT_OPTIONAL
            [InjectOptional] public string OptionalDependency { get; set; }
#endif
            protected override void Construct(DependencyBinder binder) => Constructed.Add(Assigned[Assigned.Count - 1]);
        }

        [Test]
        public void EachScopeInjectsSharedExtensionOnceBeforeConstructingIt()
        {
            var parent = new GameObject();
            var first = new GameObject();
            var second = new GameObject();
            var binding = ScriptableObject.CreateInstance<BindingExtension>();
            var reading = ScriptableObject.CreateInstance<ReadingExtension>();
            try
            {
                var root = parent.AddComponent<TestScope>();
                var values = new[] { new object(), new object() };
#if USE_INJECT_OPTIONAL
                reading.OptionalDependency = "previous";
#endif
                Build(first, values[0]);
                Build(second, values[1]);
                CollectionAssert.AreEqual(values, reading.Assigned);
                CollectionAssert.AreEqual(values, reading.Constructed);
#if USE_INJECT_OPTIONAL
                Assert.IsNull(reading.OptionalDependency);
#endif

                void Build(GameObject owner, object value)
                {
                    binding.Value = value;
                    var scope = owner.AddComponent<TestScope>();
                    scope.SetExtensions(binding, reading);
                    root.Instantiate(scope, null, instantiateFunc: (existing, _) => existing);
                }
            }
            finally
            {
                Object.DestroyImmediate(second);
                Object.DestroyImmediate(first);
                Object.DestroyImmediate(parent);
                Object.DestroyImmediate(reading);
                Object.DestroyImmediate(binding);
            }
        }

        [Test]
        public void DirectExtensionRequiresItsDependencyBeforeConstruct()
        {
            var reading = ScriptableObject.CreateInstance<ReadingExtension>();
            var container = new ScopeContainer(null, null);
            try
            {
                Assert.Throws<ConstructException>(() => new DependencyBinder(container, default).ExtendScope(reading));
                Assert.IsEmpty(reading.Constructed);
                var value = new object();
                container.Bind(typeof(object), value);
                new DependencyBinder(container, default).ExtendScope(reading);
                CollectionAssert.AreEqual(new[] { value }, reading.Assigned);
                CollectionAssert.AreEqual(new[] { value }, reading.Constructed);
            }
            finally
            {
                Object.DestroyImmediate(reading);
            }
        }
    }
}

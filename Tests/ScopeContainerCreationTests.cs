using System.Collections.Generic;
using NUnit.Framework;
using TanitakaTech.NestedDIContainer.Unity.Runtime;
using TanitakaTech.NestedDIContainer.Unity.Runtime.Core;
using UnityEngine;

namespace TanitakaTech.NestedDIContainer.Unity.Tests
{
    public class ScopeContainerCreationTests
    {
        private class DefaultScope : MonoBehaviourScope
        {
            public void Prepare()
            {
                _extendScopes = new List<ScriptableObjectExtendScope>();
#if USE_STATIC_DI_RESOLUTION
                _childInjectables = new List<Component>();
#endif
            }

            protected override void Construct(DependencyBinder binder) { }
        }

        private sealed class CustomScope : DefaultScope
        {
            public ScopeContainer Created { get; private set; }

            protected override ScopeContainer CreateScopeContainer(ScopeContainer parentScopeContainer)
            {
                Created = new ScopeContainer(this, parentScopeContainer);
                return Created;
            }
        }

        [Test]
        public void UsesTheCustomContainerWithTheActualParent()
        {
            var owner = new GameObject();
            var nested = new GameObject();
            try
            {
                var parent = owner.AddComponent<DefaultScope>();
                parent.Prepare();
                parent.Instantiate(parent, null, instantiateFunc: (existing, _) => existing);
                var value = new object();
                parent.ScopeContainer.Bind(typeof(object), value);

                var child = nested.AddComponent<CustomScope>();
                child.Prepare();
                parent.Instantiate(child, null, instantiateFunc: (existing, _) => existing);

                Assert.IsNotNull(child.Created);
                Assert.AreSame(child.Created, child.ScopeContainer);
                Assert.AreSame(child, child.ScopeContainer.Scope);
                Assert.AreSame(parent, child.ParentScope);
                Assert.AreSame(value, child.ScopeContainer.Resolve<object>());
            }
            finally
            {
                Object.DestroyImmediate(nested);
                Object.DestroyImmediate(owner);
            }
        }
    }
}

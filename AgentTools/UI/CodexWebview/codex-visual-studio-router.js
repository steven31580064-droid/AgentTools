import { i as MemoryRouter, f as useLocation, m as useNavigate } from 'codex-bundled-router';
import { n as loadReact } from 'codex-bundled-react';

export * from 'codex-bundled-router';
export { VisualStudioMemoryRouter as i };

const React = loadReact();
const startupRoute = document.querySelector('meta[name="codex-vs-startup-route"]')?.content;

function SyncHostRouter() {
    const { pathname, search, hash } = useLocation();
    const navigate = useNavigate();
    const path = pathname + search + hash;
    React.useLayoutEffect(() => {
        window.acquireVsCodeApi().postMessage({ type: 'route-changed', path });
    }, [path]);
    const onHostMessage = React.useEffectEvent(event => {
        const message = event.detail;
        switch (message.type) {
            case 'navigate-to-route':
                if (typeof message.path === 'string' && message.path.startsWith('/')) {
                    navigate(message.path, { state: message.state });
                }
                break;
            case 'navigate-back':
                navigate(-1);
                break;
            case 'navigate-forward':
                navigate(1);
                break;
            case 'focus-composer':
                window.requestAnimationFrame(() => document.querySelector('[data-codex-composer]')?.focus());
                break;
        }
    });

    React.useEffect(() => {
        function onRouterMessage(event) {
            onHostMessage(event);
        }
        window.addEventListener('codex-vs-router-message', onRouterMessage);
        window.acquireVsCodeApi().postMessage({ type: 'router-ready' });
        return () => window.removeEventListener('codex-vs-router-message', onRouterMessage);
    }, []);
    return null;
}

function VisualStudioMemoryRouter({ children, initialEntries, ...props }) {
    return React.createElement(MemoryRouter, {
        ...props,
        initialEntries: initialEntries ?? (startupRoute ? [startupRoute] : undefined)
    }, React.createElement(SyncHostRouter), children);
}

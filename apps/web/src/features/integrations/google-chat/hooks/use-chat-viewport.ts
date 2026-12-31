import { useLayoutEffect, type RefObject } from 'react';

export function useChatViewport(isOpen: boolean, panel: RefObject<HTMLElement | null>) {
  useLayoutEffect(() => {
    const viewport = window.visualViewport;
    if (!isOpen || !viewport) return;
    const resize = () => {
      const style = panel.current?.style;
      style?.setProperty('--chat-height', viewport.height + 'px');
      style?.setProperty('--chat-bottom', Math.max(0, innerHeight - viewport.height - viewport.offsetTop) + 'px');
    };
    resize();
    viewport.addEventListener('resize', resize);
    viewport.addEventListener('scroll', resize);
    return () => {
      viewport.removeEventListener('resize', resize);
      viewport.removeEventListener('scroll', resize);
    };
  }, [isOpen, panel]);
}

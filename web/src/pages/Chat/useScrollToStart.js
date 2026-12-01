import { useEffect, useRef } from 'react';

export default function useScrollToStart(active, trigger) {
  const element = useRef(null);

  useEffect(() => {
    if (active) element.current.scrollIntoView?.({ block: 'start' });
  }, [active, trigger]);

  return element;
}

'use client';

import { useState } from 'react';

export function RecordToggle() {
  const [expanded, setExpanded] = useState(false);
  return (
    <button type="button" className="eq-record-toggle" aria-expanded={expanded}
      onClick={() => setExpanded(!expanded)}>
      {expanded ? 'Fewer details' : 'More details'}
    </button>
  );
}

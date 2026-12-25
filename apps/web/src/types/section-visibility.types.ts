export interface HeadingSectionSelection {
  readonly sectionPath: string;
  readonly headingTitle: string;
}

export interface HiddenSectionItem {
  readonly id: string;
  readonly documentKey: string;
  readonly sectionPath: string;
  readonly headingTitle: string;
  readonly isHidden: boolean;
  readonly hiddenReason: string | null;
  readonly hiddenByActorId: string | null;
  readonly hiddenAtUtc: string | null;
}

import { Pipe, PipeTransform } from '@angular/core';

/** Readable label for an API enum value: "UnderReview" → "Under review", "ThirdParty" → "Third party". */
export function enumLabel(value: string | null | undefined): string {
  if (!value) return '';
  // Leave all-caps codes (UK, IN) as they are.
  if (value === value.toUpperCase()) return value;
  const words = value.replace(/([a-z0-9])([A-Z])/g, '$1 $2').toLowerCase();
  return words.charAt(0).toUpperCase() + words.slice(1);
}

@Pipe({ name: 'enumLabel' })
export class EnumLabelPipe implements PipeTransform {
  transform(value: string | null | undefined): string {
    return enumLabel(value);
  }
}

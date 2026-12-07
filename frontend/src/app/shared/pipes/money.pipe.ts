import { Pipe, PipeTransform } from '@angular/core';
import { Money } from '../../models/common.models';

/** Formats API money ({ amount, currency }) in the user's locale, e.g. "£4,200.00". Empty for null. */
@Pipe({ name: 'money' })
export class MoneyPipe implements PipeTransform {
  transform(value: Money | null | undefined): string {
    if (!value) return '';
    return new Intl.NumberFormat(undefined, { style: 'currency', currency: value.currency }).format(value.amount);
  }
}

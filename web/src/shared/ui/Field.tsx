// Field (design-system catalogue; ui-spec §4, §13): label above, `*` for required, help text, error under the
// field linked with aria-describedby and aria-invalid, counter where a limit exists. Prototype `.field`.
import { useId, type InputHTMLAttributes } from 'react';
import { Icon } from './Icon';
import './field.css';

type Props = Omit<InputHTMLAttributes<HTMLInputElement>, 'id'> & {
  label: string;
  error?: string | undefined;
  help?: string | undefined;
  /** Text shown as the counter, already formatted in the UI language (e.g. «٣٢ / ١٠٠»). */
  counter?: string | undefined;
};

export function Field({ label, error, help, counter, required, ...input }: Props) {
  const id = useId();
  const described = [help ? `${id}-h` : '', error ? `${id}-e` : ''].filter(Boolean).join(' ') || undefined;
  return (
    <div className={error ? 'field has-err' : 'field'}>
      <label htmlFor={id}>
        {label}
        {required ? <span className="req" aria-hidden="true">*</span> : null}
        {counter ? <span className="counter num-t">{counter}</span> : null}
      </label>
      <input {...input} id={id} required={required} aria-invalid={error ? true : undefined} aria-describedby={described} />
      {help ? <div className="help" id={`${id}-h`}>{help}</div> : null}
      <div className="err" id={`${id}-e`}>
        {error ? (<><Icon name="alert" />{error}</>) : null}
      </div>
    </div>
  );
}

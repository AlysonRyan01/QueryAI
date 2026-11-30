import { useQuery } from '@tanstack/react-query';
import { AI_USAGE_QUERY_KEY, getAiUsage } from '../../api/ai.js';
import ErrorMessage from '../../components/ErrorMessage.jsx';
import Spinner from '../../components/Spinner.jsx';
import { consumptionText, questionCountText } from './aiFormat.js';
import styles from './AiSettings.module.css';
import settingsStyles from './SettingsPage.module.css';

const PERIODS = [
  { key: 'today', label: 'Hoje' },
  { key: 'month', label: 'Neste mês' },
];

export default function AiUsage({ limits }) {
  const { data, error, isPending } = useQuery({
    queryKey: AI_USAGE_QUERY_KEY,
    queryFn: ({ signal }) => getAiUsage(signal),
  });

  return (
    <>
      <h3 className={styles.subtitle}>Uso</h3>
      {isPending && <Spinner />}
      <ErrorMessage error={error} />
      {data && (
        <dl className={settingsStyles.details}>
          {PERIODS.map(({ key, label }) => (
            <div key={key} className={styles.period}>
              <dt>{label}</dt>
              <dd>{`${questionCountText(data[key].questions)} · ${consumptionText(data[key])}`}</dd>
            </div>
          ))}
        </dl>
      )}
      <p className={styles.muted}>
        {`Limites: ${limits.perMinute} perguntas por minuto e ${limits.perDay} por dia. Dias e meses em UTC.`}
      </p>
    </>
  );
}

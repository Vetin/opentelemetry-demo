// Copyright The OpenTelemetry Authors
// SPDX-License-Identifier: Apache-2.0

import { useEffect, useState } from 'react';
import { CypressFields } from '../../utils/enums/CypressFields';
import * as S from './OrderInsights.styled';

type InsightStatus = 'ready' | 'pending' | 'unavailable';

interface OrderInsightsResponse {
  status: InsightStatus;
  itemCount?: number;
  categories?: string[];
}

interface Props {
  orderId: string;
}

const maxPollAttempts = 4;
const pollDelayMs = 1500;

const OrderInsights = ({ orderId }: Props) => {
  const [insights, setInsights] = useState<OrderInsightsResponse>();

  useEffect(() => {
    if (!orderId) {
      return;
    }

    let cancelled = false;
    let timeout: ReturnType<typeof setTimeout> | undefined;

    const load = async (attempt: number) => {
      try {
        const response = await fetch(`/api/order-insights/${encodeURIComponent(orderId)}`);
        if (cancelled) {
          return;
        }

        if (response.status === 204) {
          setInsights(undefined);
          return;
        }

        if (response.status === 200) {
          setInsights(await response.json() as OrderInsightsResponse);
          return;
        }

        if (response.status === 202 || response.status === 404) {
          setInsights({ status: 'pending' });
          if (attempt < maxPollAttempts) {
            timeout = setTimeout(() => void load(attempt + 1), pollDelayMs);
          } else {
            setInsights({ status: 'unavailable' });
          }
          return;
        }

        setInsights({ status: 'unavailable' });
      } catch {
        if (!cancelled) {
          setInsights({ status: 'unavailable' });
        }
      }
    };

    void load(1);
    return () => {
      cancelled = true;
      if (timeout) {
        clearTimeout(timeout);
      }
    };
  }, [orderId]);

  if (!insights) {
    return null;
  }

  if (insights.status === 'ready') {
    const categorySummary = insights.categories && insights.categories.length > 0
      ? ` Categories: ${insights.categories.join(', ')}.`
      : '';

    return (
      <S.Card data-cy={CypressFields.OrderInsights}>
        <S.Title>Order Insights</S.Title>
        <S.Message>Your order contains {insights.itemCount} items.{categorySummary}</S.Message>
      </S.Card>
    );
  }

  if (insights.status === 'unavailable') {
    return (
      <S.Card data-cy={CypressFields.OrderInsights}>
        <S.Title>Order Insights</S.Title>
        <S.Message>Order insights are temporarily unavailable.</S.Message>
      </S.Card>
    );
  }

  return (
    <S.Card data-cy={CypressFields.OrderInsights}>
      <S.Title>Order Insights</S.Title>
      <S.Message>Order insights are being prepared.</S.Message>
    </S.Card>
  );
};

export default OrderInsights;

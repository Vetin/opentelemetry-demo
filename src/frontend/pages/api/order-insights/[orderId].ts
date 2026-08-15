// Copyright The OpenTelemetry Authors
// SPDX-License-Identifier: Apache-2.0

import type { NextApiRequest, NextApiResponse } from 'next';
import InstrumentationMiddleware from '../../../utils/telemetry/InstrumentationMiddleware';

type InsightStatus = 'ready' | 'pending' | 'unavailable';

interface OrderInsightsResponse {
  status: InsightStatus;
  itemCount?: number;
  categories?: string[];
}

const handler = async ({ method, query }: NextApiRequest, res: NextApiResponse<OrderInsightsResponse>) => {
  if (method !== 'GET') {
    return res.status(405).end();
  }

  const orderId = query.orderId;
  const serviceAddress = process.env.ORDER_INSIGHTS_ADDR;
  if (!serviceAddress) {
    return res.status(204).end();
  }

  if (typeof orderId !== 'string') {
    return res.status(503).json({ status: 'unavailable' });
  }

  const controller = new AbortController();
  const timeout = setTimeout(() => controller.abort(), 1000);

  try {
    const upstreamResponse = await fetch(
      `${serviceAddress}/order-insights/${encodeURIComponent(orderId)}`,
      { signal: controller.signal }
    );

    if (upstreamResponse.status === 200 || upstreamResponse.status === 202) {
      return res.status(upstreamResponse.status).json(await upstreamResponse.json() as OrderInsightsResponse);
    }

    if (upstreamResponse.status === 404) {
      return res.status(404).end();
    }

    return res.status(503).json({ status: 'unavailable' });
  } catch {
    return res.status(503).json({ status: 'unavailable' });
  } finally {
    clearTimeout(timeout);
  }
};

export default InstrumentationMiddleware(handler);

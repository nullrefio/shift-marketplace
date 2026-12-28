import { render } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import {
  BarChart,
  formatChartValue,
  Funnel,
  Heatmap,
  Histogram,
  LineChart,
  niceTicks,
  Sparkline,
} from './index'

describe('chart number formats', () => {
  it('formats currency compactly from 1,000 up', () => {
    expect(formatChartValue(950, 'currency')).toBe('$950')
    expect(formatChartValue(1200, 'currency')).toBe('$1.2K')
    expect(formatChartValue(2_402_279, 'currency')).toBe('$2.4M')
    expect(formatChartValue(-1500, 'currency')).toBe('-$1.5K')
  })
  it('formats percent and hours', () => {
    expect(formatChartValue(29.64, 'percent')).toBe('29.6%')
    expect(formatChartValue(8, 'hours')).toBe('8h')
    expect(formatChartValue(72, 'hours')).toBe('3 days')
  })
  it('picks round axis ticks that cover the maximum', () => {
    expect(niceTicks(96)).toEqual([0, 25, 50, 75, 100])
    expect(niceTicks(0)).toEqual([0, 1])
    expect(niceTicks(2_402_279).at(-1)).toBeGreaterThanOrEqual(2_402_279)
  })
})

const months = ['Apr', 'May', 'Jun']

describe('charts', () => {
  it('LineChart with a comparison line', () => {
    const { container } = render(
      <LineChart
        labels={months}
        series={[{ name: 'Revenue', values: [100, 200, 300] }]}
        comparison={{ name: 'Last year', values: [90, 150, 210] }}
        format="currency"
        summary="Revenue rose to $300 in June"
      />,
    )
    expect(container).toMatchSnapshot()
  })
  it('BarChart vertical, horizontal and stacked', () => {
    const data = [
      { label: 'North', values: [30, 10] },
      { label: 'South', values: [20, 5] },
    ]
    expect(
      render(
        <BarChart
          data={data}
          names={['Filled', 'Unfilled']}
          stacked
          format="count"
          summary="Shifts by facility"
        />,
      ).container,
    ).toMatchSnapshot()
    expect(
      render(
        <BarChart
          data={[
            { label: 'North', values: [30] },
            { label: 'South', values: [20] },
          ]}
          names={['Filled']}
          orientation="horizontal"
          format="count"
          summary="Filled"
        />,
      ).container,
    ).toMatchSnapshot()
  })
  it('Heatmap, Funnel, Histogram and Sparkline', () => {
    expect(
      render(
        <Heatmap
          rows={['Day', 'Night']}
          columns={['Mon', 'Tue']}
          values={[
            [1, 4],
            [0, 2],
          ]}
          summary="Unfilled shifts by day"
        />,
      ).container,
    ).toMatchSnapshot()
    expect(
      render(
        <Funnel
          steps={[
            { label: 'Offered', value: 100 },
            { label: 'Viewed', value: 60 },
          ]}
          summary="Offer funnel"
        />,
      ).container,
    ).toMatchSnapshot()
    expect(
      render(
        <Histogram
          buckets={[
            { label: '<1h', count: 3 },
            { label: '1-4h', count: 5 },
          ]}
          summary="Time to fill"
        />,
      ).container,
    ).toMatchSnapshot()
    expect(
      render(<Sparkline values={[1, 3, 2, 5]} summary="Trend up" />).container,
    ).toMatchSnapshot()
  })
  it('every chart exposes its summary as an aria-label and its numbers as a table', () => {
    const { container, getByRole } = render(
      <Funnel steps={[{ label: 'Offered', value: 100 }]} summary="Offer funnel" />,
    )
    expect(getByRole('img', { name: 'Offer funnel' })).toBeInTheDocument()
    expect(container.querySelector('table')).not.toBeNull()
  })
  it('a single series has no legend, two do', () => {
    expect(
      render(
        <Histogram buckets={[{ label: 'a', count: 1 }]} summary="s" />,
      ).container.querySelector('.chart-legend'),
    ).toBeNull()
    expect(
      render(
        <BarChart
          data={[{ label: 'a', values: [1, 2] }]}
          names={['x', 'y']}
          format="count"
          summary="s"
        />,
      ).container.querySelector('.chart-legend'),
    ).not.toBeNull()
  })
  it('a stacked bar leaves a gap between segments', () => {
    const { container } = render(
      <BarChart
        data={[{ label: 'a', values: [10, 10] }]}
        names={['x', 'y']}
        stacked
        format="count"
        summary="s"
      />,
    )
    expect(container.querySelectorAll('path').length).toBe(2)
  })
  it('sparkline with fewer than two points renders nothing', () => {
    expect(render(<Sparkline values={[1]} summary="x" />).container.firstChild).toBeNull()
  })
})
